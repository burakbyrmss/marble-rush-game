using MarbleRush.Core.Events;

namespace MarbleRush.Features.Players
{
    /// <summary>
    /// One marble in a race: either a Player (a Viewer who joined) or a numbered House Marble.
    /// </summary>
    public sealed class RaceEntrant
    {
        /// <summary>The Player's viewer identity, or null for a House Marble.</summary>
        public Viewer Viewer { get; }

        /// <summary>1-based House Marble number ("EV 1", "EV 2", …), or 0 for a Player.</summary>
        public int HouseNumber { get; }

        public bool IsHouseMarble => Viewer == null;

        RaceEntrant(Viewer viewer, int houseNumber)
        {
            Viewer = viewer;
            HouseNumber = houseNumber;
        }

        public static RaceEntrant ForPlayer(Viewer viewer) => new RaceEntrant(viewer, 0);
        public static RaceEntrant ForHouseMarble(int number) => new RaceEntrant(null, number);

        public override string ToString() => IsHouseMarble ? $"House Marble {HouseNumber}" : Viewer.ToString();
    }
}
