using System;
using System.Collections.Generic;
using System.Linq;
using MarbleRush.Features.Players;

namespace MarbleRush.Features.Racing
{
    /// <summary>How one marble's race ended.</summary>
    public readonly struct MarbleOutcome
    {
        public RaceEntrant Entrant { get; }
        /// <summary>1 for the first marble across the Finish Line, 2 for the next, …; 0 for DNF.</summary>
        public int FinishOrder { get; }
        /// <summary>0 at the start, 1 at the Finish Line.</summary>
        public float Progress { get; }

        public bool Finished => FinishOrder > 0;

        public MarbleOutcome(RaceEntrant entrant, int finishOrder, float progress)
        {
            Entrant = entrant ?? throw new ArgumentNullException(nameof(entrant));
            FinishOrder = finishOrder;
            Progress = progress;
        }
    }

    /// <summary>One line of a race's results.</summary>
    public sealed class RankedEntrant
    {
        public int Place { get; }
        public RaceEntrant Entrant { get; }
        public bool IsDnf { get; }
        public float Progress { get; }

        public RankedEntrant(int place, RaceEntrant entrant, bool isDnf, float progress)
        {
            Place = place;
            Entrant = entrant;
            IsDnf = isDnf;
            Progress = progress;
        }
    }

    /// <summary>Finishing order of a race (requirements §7).</summary>
    public static class RaceRanking
    {
        /// <summary>
        /// Finishers first, in crossing order; then DNF marbles, furthest Progress first.
        /// Equal Progress keeps the input order.
        /// </summary>
        public static IReadOnlyList<RankedEntrant> Rank(IEnumerable<MarbleOutcome> outcomes)
        {
            List<MarbleOutcome> all = outcomes.ToList();
            IEnumerable<MarbleOutcome> finishers = all.Where(o => o.Finished).OrderBy(o => o.FinishOrder);
            IEnumerable<MarbleOutcome> dnf = all.Where(o => !o.Finished).OrderByDescending(o => o.Progress);

            return finishers.Concat(dnf)
                .Select((o, index) => new RankedEntrant(index + 1, o.Entrant, !o.Finished, o.Finished ? 1f : o.Progress))
                .ToList();
        }
    }
}
