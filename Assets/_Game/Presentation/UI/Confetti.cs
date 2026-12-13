using UnityEngine;
using UnityEngine.UI;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Confetti drawn as small UI rectangles on the stream overlay: a fixed pool of pieces thrown up and left to fall.
    /// Plain uGUI, so it sits above the 3D scene and needs no particle setup.
    /// </summary>
    public sealed class Confetti
    {
        const float Gravity = 1500f;      // Canvas units per second².
        const float LifeSeconds = 2.4f;
        const float FadeSeconds = 0.6f;

        static readonly Color[] Colors =
        {
            new Color(1f, 0.84f, 0.29f), new Color(0.98f, 0.36f, 0.45f), new Color(0.4f, 0.85f, 1f),
            new Color(0.55f, 1f, 0.55f), new Color(0.8f, 0.55f, 1f), Color.white,
        };

        struct Piece
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Spin;
            public float Age;
            public bool Alive;
        }

        readonly RectTransform _layer;
        readonly Piece[] _pieces;
        int _next;

        public Confetti(RectTransform layer, int poolSize)
        {
            _layer = layer;
            _pieces = new Piece[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                RectTransform rect = Ui.Panel(layer, "Confetti", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Color.white);
                rect.gameObject.SetActive(false);
                _pieces[i] = new Piece { Rect = rect, Image = rect.GetComponent<Image>() };
            }
        }

        /// <summary>Throws <paramref name="count"/> pieces from a point given in normalized layer coordinates (0–1).</summary>
        public void Burst(int count, Vector2 normalizedOrigin, float power = 1f)
        {
            Vector2 size = _layer.rect.size;
            Vector2 origin = (normalizedOrigin - new Vector2(0.5f, 0.5f)) * size;
            for (int i = 0; i < count; i++)
            {
                ref Piece piece = ref _pieces[_next];
                _next = (_next + 1) % _pieces.Length; // When the pool is busy, the oldest pieces are reused.

                piece.Alive = true;
                piece.Age = Random.Range(0f, 0.3f);
                piece.Velocity = new Vector2(Random.Range(-650f, 650f), Random.Range(600f, 1500f)) * power;
                piece.Spin = Random.Range(-540f, 540f);
                piece.Rect.sizeDelta = new Vector2(Random.Range(14f, 24f), Random.Range(8f, 12f));
                piece.Rect.anchoredPosition = origin;
                piece.Rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                piece.Image.color = Colors[Random.Range(0, Colors.Length)];
                piece.Rect.gameObject.SetActive(true);
            }
        }

        public void Update(float deltaSeconds)
        {
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref Piece piece = ref _pieces[i];
                if (!piece.Alive)
                    continue;

                piece.Age += deltaSeconds;
                if (piece.Age >= LifeSeconds)
                {
                    piece.Alive = false;
                    piece.Rect.gameObject.SetActive(false);
                    continue;
                }

                piece.Velocity.y -= Gravity * deltaSeconds;
                piece.Velocity.x *= 1f - 0.8f * deltaSeconds; // Air drag, so pieces flutter down instead of flying off.
                piece.Rect.anchoredPosition += piece.Velocity * deltaSeconds;
                piece.Rect.Rotate(0f, 0f, piece.Spin * deltaSeconds);

                Color color = piece.Image.color;
                color.a = Mathf.Clamp01((LifeSeconds - piece.Age) / FadeSeconds);
                piece.Image.color = color;
            }
        }
    }
}
