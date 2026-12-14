using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MarbleRush.Core.Events;
using UnityEngine;

namespace MarbleRush.Integrations
{
    public enum ConnectionStatus
    {
        Stopped,
        Connecting,
        Connected,
        Disconnected,
    }

    /// <summary>
    /// The live Event Source (requirements §8): TikFinity's local WebSocket on the same PC. The connection runs on a
    /// background task and reconnects every few seconds after a drop; the Race Cycle never waits for it.
    /// Unity objects may only be touched on the main thread, so messages are queued and turned into Live Events in
    /// <see cref="Tick"/>, which the Composition Root calls every frame.
    /// <para>
    /// With a capture path set, every raw message is also appended to that file (up to 2 MB). Captures contain viewer
    /// names and ids: they stay on this PC and are only for checking TikFinity's format.
    /// </para>
    /// </summary>
    public sealed class TikFinitySource : ILiveEventSource, IDisposable
    {
        const int ReceiveBufferBytes = 16 * 1024;
        const int MaxMessageBytes = 1024 * 1024;
        const long MaxCaptureBytes = 2 * 1024 * 1024;
        const int MaxMessagesPerTick = 500;

        readonly Uri _url;
        readonly TimeSpan _reconnectDelay;
        readonly string _capturePath;
        readonly ConcurrentQueue<string> _messages = new ConcurrentQueue<string>();
        readonly object _captureLock = new object();
        CancellationTokenSource _running;
        int _status = (int)ConnectionStatus.Stopped;
        ConnectionStatus _reportedStatus = ConnectionStatus.Stopped;
        int _invalidMessages;

        public TikFinitySource(Uri url, float reconnectSeconds = 5f, string capturePath = null)
        {
            _url = url ?? throw new ArgumentNullException(nameof(url));
            _reconnectDelay = TimeSpan.FromSeconds(Math.Max(0.5f, reconnectSeconds));
            _capturePath = string.IsNullOrEmpty(capturePath) ? null : capturePath;
        }

        public event Action<ChatReceived> ChatReceived;
        public event Action<GiftReceived> GiftReceived;

        /// <summary>Raised on the main thread, from <see cref="Tick"/>.</summary>
        public event Action<ConnectionStatus> StatusChanged;

        public Uri Url => _url;
        public ConnectionStatus Status => _reportedStatus;
        public bool IsRunning => _running != null;

        public void Start()
        {
            if (_running != null)
                return;
            _running = new CancellationTokenSource();
            CancellationToken token = _running.Token;
            Task.Run(() => RunAsync(token));
        }

        public void Stop()
        {
            if (_running == null)
                return;
            _running.Cancel();
            _running.Dispose();
            _running = null;
            SetStatus(ConnectionStatus.Stopped);
            while (_messages.TryDequeue(out _)) { } // Nothing from the old connection leaks into the next one.
        }

        /// <summary>Main thread: reports status changes and raises the queued messages as Live Events.</summary>
        public void Tick()
        {
            var status = (ConnectionStatus)Volatile.Read(ref _status);
            if (status != _reportedStatus)
            {
                _reportedStatus = status;
                StatusChanged?.Invoke(status);
            }

            for (int i = 0; i < MaxMessagesPerTick && _messages.TryDequeue(out string raw); i++)
            {
                switch (TikFinityMessage.Parse(raw, out ChatReceived chat, out GiftReceived gift))
                {
                    case TikFinityMessage.Kind.Chat: ChatReceived?.Invoke(chat); break;
                    case TikFinityMessage.Kind.Gift: GiftReceived?.Invoke(gift); break;
                    case TikFinityMessage.Kind.Invalid:
                        if (_invalidMessages++ < 5)
                            Debug.LogWarning($"[TikFinity] Could not read a message: {Shorten(raw)}");
                        break;
                }
            }
        }

        async Task RunAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                using (var socket = new ClientWebSocket())
                {
                    try
                    {
                        SetStatus(ConnectionStatus.Connecting, token);
                        await socket.ConnectAsync(_url, token).ConfigureAwait(false);
                        SetStatus(ConnectionStatus.Connected, token);
                        await ReceiveAsync(socket, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception e) when (e is WebSocketException || e is IOException || e is InvalidOperationException)
                    {
                        // TikFinity is closed or restarting: try again shortly.
                    }
                    catch (Exception e)
                    {
                        // Anything else is unexpected, but the reconnect loop must survive it.
                        Debug.LogWarning($"[TikFinity] Connection error: {e.GetType().Name}: {e.Message}");
                    }
                }

                if (token.IsCancellationRequested)
                    return;
                SetStatus(ConnectionStatus.Disconnected, token);
                try
                {
                    await Task.Delay(_reconnectDelay, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        async Task ReceiveAsync(ClientWebSocket socket, CancellationToken token)
        {
            var buffer = new byte[ReceiveBufferBytes];
            var message = new MemoryStream();
            while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
            {
                WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                    return;

                message.Write(buffer, 0, result.Count);
                if (message.Length > MaxMessageBytes)
                {
                    message.SetLength(0); // Not a message the game cares about; drop it rather than grow without limit.
                    continue;
                }
                if (!result.EndOfMessage)
                    continue;

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    string raw = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                    _messages.Enqueue(raw);
                    Capture(raw);
                }
                message.SetLength(0);
            }
        }

        void SetStatus(ConnectionStatus status) => Volatile.Write(ref _status, (int)status);

        /// <summary>From the background task: a stopped source never reports a connection state again.</summary>
        void SetStatus(ConnectionStatus status, CancellationToken token)
        {
            if (!token.IsCancellationRequested)
                SetStatus(status);
        }

        void Capture(string raw)
        {
            if (_capturePath == null)
                return;
            lock (_captureLock)
            {
                try
                {
                    var file = new FileInfo(_capturePath);
                    if (file.Exists && file.Length > MaxCaptureBytes)
                        return;
                    File.AppendAllText(_capturePath, DateTime.Now.ToString("HH:mm:ss.fff ") + raw + Environment.NewLine, Encoding.UTF8);
                }
                catch (IOException)
                {
                    // A capture is a debugging aid; it must never disturb the stream.
                }
            }
        }

        static string Shorten(string raw) => raw.Length <= 200 ? raw : raw.Substring(0, 200) + "…";

        public void Dispose() => Stop();
    }
}
