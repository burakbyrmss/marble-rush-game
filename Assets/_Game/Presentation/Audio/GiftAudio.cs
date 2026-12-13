using MarbleRush.Features.Cosmetics;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>Gift chimes scaled by Gift Tier (requirements §12b). A spam burst is capped so it never turns into noise.</summary>
    public sealed class GiftAudio : MonoBehaviour
    {
        readonly SoundThrottle _chimes = new SoundThrottle(maxPlays: 2, windowSeconds: 0.25f);

        GiftRouter _router;
        AudioSource _voice;
        AudioClip[] _byTier;

        public void Bind(GiftRouter router)
        {
            _router = router;
            _byTier = new[]
            {
                RaceAudio.Clip("Gift Small", SfxSynth.GiftSmall()),
                RaceAudio.Clip("Gift Medium", SfxSynth.GiftMedium()),
                RaceAudio.Clip("Gift Large", SfxSynth.GiftLarge()),
            };

            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;

            _router.RacerGift += Play;
            _router.SpectatorGift += Play;
        }

        void OnDestroy()
        {
            if (_router == null) return;
            _router.RacerGift -= Play;
            _router.SpectatorGift -= Play;
        }

        void Play(SupporterGift gift)
        {
            // Large gifts always sound: they are rare and the celebration needs its chime.
            if (gift.Tier != GiftTier.Large && !_chimes.TryPlay(Time.time))
                return;
            _voice.PlayOneShot(_byTier[(int)gift.Tier], 0.7f);
        }
    }
}
