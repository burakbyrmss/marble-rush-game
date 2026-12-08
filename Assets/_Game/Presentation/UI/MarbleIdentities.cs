using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Players;
using TMPro;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// The one place that decides how an entrant looks: its Player Color and its Name Label text (requirements §4,
    /// §5). Shared by the labels above marbles and the Results screen so both always agree.
    /// </summary>
    public sealed class MarbleIdentities
    {
        /// <summary>Bright, high-contrast colors that read well on the dark track. Grey is reserved for House Marbles.</summary>
        public static readonly Color[] Palette =
        {
            Hex(0xE6194B), Hex(0x3CB44B), Hex(0xFFE119), Hex(0xF58231),
            Hex(0xB26BFF), Hex(0x42D4F4), Hex(0xF032E6), Hex(0xBFEF45),
            Hex(0xFABED4), Hex(0x2AB7A9), Hex(0xDCBEFF), Hex(0xFFC857),
            Hex(0xFF6F61), Hex(0xAAFFC3), Hex(0x7FB3FF), Hex(0xFFD8B1),
        };

        public static readonly Color HouseColor = Hex(0x7A7A80);

        readonly PlayerColorAssigner _colors = new PlayerColorAssigner(Palette.Length);
        readonly StringTable _strings;
        readonly TMP_FontAsset _font;

        public MarbleIdentities(StringTable strings, TMP_FontAsset font)
        {
            _strings = strings;
            _font = font;
        }

        /// <summary>Call when a new Lobby opens: colors are assigned per race.</summary>
        public void StartNewRace() => _colors.Reset();

        public Color ColorOf(RaceEntrant entrant) =>
            entrant.IsHouseMarble ? HouseColor : Palette[_colors.ColorOf(entrant.Viewer.UserId)];

        public string LabelOf(RaceEntrant entrant) =>
            entrant.IsHouseMarble
                ? _strings.Format(TextKeys.HouseLabel, entrant.HouseNumber)
                : NameLabelFormatter.Format(entrant.Viewer.Nickname, entrant.Viewer.Username, CanRender);

        /// <summary>Asks the font (and its fallbacks) by full code point, so emoji outside the 16-bit range are checked correctly.</summary>
        bool CanRender(int codePoint) =>
            _font == null || _font.HasCharacters(char.ConvertFromUtf32(codePoint), out uint[] _, searchFallbacks: true, tryAddCharacter: true);

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
