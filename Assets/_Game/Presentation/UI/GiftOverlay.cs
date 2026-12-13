using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Players;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// The on-stream side of gifts (requirements §9). Spectators get a thank-you banner (Small), a banner with confetti
    /// (Medium) or a 3 s full-screen celebration (Large). A Player's Large gift gets a short spotlight callout on top of
    /// its marble effects. Banners go through a <see cref="BannerQueue{T}"/>, so a spam burst merges into "+N more".
    /// </summary>
    public sealed class GiftOverlay : MonoBehaviour
    {
        const float CelebrationSeconds = 3f;
        const float CalloutSeconds = 2.5f;
        const float PopSeconds = 0.25f;
        const float FadeSeconds = 0.4f;
        const float RowTop = 0.985f;
        const float RowHeight = 0.027f;
        const float RowGap = 0.004f;
        const string Gold = "#FFD54A";

        static readonly Color[] RowColors =
        {
            new Color(0.05f, 0.06f, 0.12f, 0.82f), // Small
            new Color(0.32f, 0.12f, 0.45f, 0.88f), // Medium
            new Color(0.5f, 0.36f, 0.05f, 0.9f),   // Large (shown as a banner while a celebration is already on screen)
        };

        GiftRouter _router;
        StringTable _strings;
        MarbleIdentities _identities;
        BannerQueue<SupporterGift> _banners;
        Confetti _confetti;

        Image[] _rows;
        TextMeshProUGUI[] _rowTexts;
        Image _moreRow;
        TextMeshProUGUI _moreText;

        RectTransform _celebration;
        CanvasGroup _celebrationFade;
        TextMeshProUGUI _celebrationTitle;
        TextMeshProUGUI _celebrationLine;
        float _celebrationLeft;

        TextMeshProUGUI _callout;
        CanvasGroup _calloutFade;
        float _calloutLeft;

        public void Bind(GiftRouter router, StringTable strings, MarbleIdentities identities, RectTransform root, int maxBanners, float bannerSeconds)
        {
            _router = router;
            _strings = strings;
            _identities = identities;
            _banners = new BannerQueue<SupporterGift>(maxBanners, bannerSeconds);

            RectTransform layer = Ui.Panel(root, "Gifts", Vector2.zero, Vector2.one);
            BuildBanners(layer, maxBanners);
            BuildCelebration(layer);
            _callout = Ui.Text(layer, "Spotlight Callout", 72f, TextAlignmentOptions.Center, new Vector2(0.02f, 0.74f), new Vector2(0.98f, 0.82f));
            _callout.fontStyle = FontStyles.Bold;
            _calloutFade = _callout.gameObject.AddComponent<CanvasGroup>();
            _callout.gameObject.SetActive(false);
            _confetti = new Confetti(Ui.Panel(layer, "Confetti", Vector2.zero, Vector2.one), poolSize: 160);

            _banners.Changed += RefreshBanners;
            _router.SpectatorGift += OnSpectatorGift;
            _router.RacerGift += OnRacerGift;
            RefreshBanners();
        }

        void OnDestroy()
        {
            if (_router == null) return;
            _router.SpectatorGift -= OnSpectatorGift;
            _router.RacerGift -= OnRacerGift;
        }

        void BuildBanners(RectTransform layer, int count)
        {
            _rows = new Image[count];
            _rowTexts = new TextMeshProUGUI[count];
            for (int i = 0; i < count; i++)
                (_rows[i], _rowTexts[i]) = Row(layer, $"Gift Banner {i + 1}", i);
            (_moreRow, _moreText) = Row(layer, "Gift Banner More", count);
        }

        static (Image, TextMeshProUGUI) Row(RectTransform layer, string name, int index)
        {
            float top = RowTop - index * (RowHeight + RowGap);
            RectTransform rect = Ui.Panel(layer, name, new Vector2(0.04f, top - RowHeight), new Vector2(0.96f, top), RowColors[0]);
            TextMeshProUGUI text = Ui.Text(rect, "Text", 34f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            return (rect.GetComponent<Image>(), text);
        }

        void BuildCelebration(RectTransform layer)
        {
            _celebration = Ui.Panel(layer, "Celebration", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.45f));
            _celebrationTitle = Ui.Text(_celebration, "Title", 110f, TextAlignmentOptions.Center, new Vector2(0f, 0.5f), new Vector2(1f, 0.62f));
            _celebrationTitle.fontStyle = FontStyles.Bold;
            _celebrationLine = Ui.Text(_celebration, "Line", 52f, TextAlignmentOptions.Center, new Vector2(0f, 0.43f), new Vector2(1f, 0.5f));
            _celebrationFade = _celebration.gameObject.AddComponent<CanvasGroup>();
            _celebration.gameObject.SetActive(false);
        }

        void OnSpectatorGift(SupporterGift gift)
        {
            switch (gift.Tier)
            {
                case GiftTier.Small:
                    _banners.Add(gift);
                    break;
                case GiftTier.Medium:
                    _banners.Add(gift);
                    _confetti.Burst(40, new Vector2(0.5f, 0.9f), 0.7f);
                    break;
                case GiftTier.Large when _celebrationLeft <= 0f:
                    Celebrate(gift);
                    break;
                case GiftTier.Large:
                    _banners.Add(gift);
                    _confetti.Burst(60, new Vector2(0.5f, 0.9f), 0.8f);
                    break;
            }
        }

        void OnRacerGift(SupporterGift gift)
        {
            if (gift.Tier != GiftTier.Large)
                return; // Small and Medium show on the marble only.

            RaceEntrant entrant = RaceEntrant.ForPlayer(gift.Viewer);
            string color = "#" + ColorUtility.ToHtmlStringRGB(_identities.ColorOf(entrant));
            _callout.text = _strings.Format(TextKeys.GiftCallout, $"<color={color}>{Ui.NoParse(_identities.LabelOf(entrant))}</color>");
            _callout.gameObject.SetActive(true);
            _calloutLeft = CalloutSeconds;
            _confetti.Burst(50, new Vector2(0.5f, 0.78f), 0.8f);
        }

        void Celebrate(SupporterGift gift)
        {
            _celebrationTitle.text = _strings.Format(TextKeys.GiftCelebrationTitle, $"<color={Gold}>{Name(gift)}</color>");
            _celebrationLine.text = _strings.Format(TextKeys.GiftCelebrationLine, Name(gift), Ui.NoParse(gift.GiftName), gift.Count);
            _celebration.gameObject.SetActive(true);
            _celebrationLeft = CelebrationSeconds;
            _confetti.Burst(70, new Vector2(0.25f, 0.45f), 1.1f);
            _confetti.Burst(70, new Vector2(0.75f, 0.45f), 1.1f);
        }

        void Update()
        {
            if (_banners == null)
                return;

            float delta = Time.deltaTime;
            _banners.Tick(delta);
            _confetti.Update(delta);
            _celebrationLeft = Animate(_celebrationFade, _celebrationTitle.rectTransform, _celebrationLeft, CelebrationSeconds, delta);
            _calloutLeft = Animate(_calloutFade, _callout.rectTransform, _calloutLeft, CalloutSeconds, delta);
        }

        /// <summary>Counts a timed element down: it pops in, holds, fades out, then hides. Returns the time left.</summary>
        static float Animate(CanvasGroup element, RectTransform pop, float left, float total, float delta)
        {
            if (left <= 0f)
                return 0f;

            left -= delta;
            if (left <= 0f)
            {
                element.gameObject.SetActive(false);
                return 0f;
            }

            float shown = total - left;
            pop.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, EaseOutBack(Mathf.Clamp01(shown / PopSeconds)));
            element.alpha = Mathf.Clamp01(left / FadeSeconds);
            return left;
        }

        static float EaseOutBack(float t)
        {
            const float overshoot = 1.70158f;
            float u = t - 1f;
            return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
        }

        void RefreshBanners()
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                bool shown = i < _banners.Visible.Count;
                _rows[i].gameObject.SetActive(shown);
                if (!shown)
                    continue;

                SupporterGift gift = _banners.Visible[i];
                _rows[i].color = RowColors[(int)gift.Tier];
                _rowTexts[i].text = _strings.Format(TextKeys.GiftThanks, $"<color={Gold}>{Name(gift)}</color>", Ui.NoParse(gift.GiftName), gift.Count);
            }

            _moreRow.gameObject.SetActive(_banners.MoreCount > 0);
            if (_banners.MoreCount > 0)
                _moreText.text = _strings.Format(TextKeys.GiftMore, _banners.MoreCount);
        }

        /// <summary>A spectator's name, formatted like a Name Label. Spectators get no Player Color, so none is used up.</summary>
        string Name(SupporterGift gift) => Ui.NoParse(_identities.LabelOf(RaceEntrant.ForPlayer(gift.Viewer)));
    }
}
