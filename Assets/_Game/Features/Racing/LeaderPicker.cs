using System.Collections.Generic;

namespace MarbleRush.Features.Racing
{
    /// <summary>Where one marble stands in the race right now.</summary>
    public readonly struct RaceStanding
    {
        /// <summary>1, 2, … once across the Finish Line; 0 while still racing.</summary>
        public int FinishOrder { get; }
        /// <summary>0 at the start, 1 at the Finish Line.</summary>
        public float Progress { get; }

        public RaceStanding(int finishOrder, float progress)
        {
            FinishOrder = finishOrder;
            Progress = progress;
        }
    }

    /// <summary>
    /// Picks the Leaders: the marbles currently in front, finishers first in crossing order, then by Progress.
    /// Allocation-free, because it runs every physics step.
    /// </summary>
    public static class LeaderPicker
    {
        public const int LeaderCount = 3;

        public static bool IsAhead(RaceStanding a, RaceStanding b)
        {
            bool aFinished = a.FinishOrder > 0;
            bool bFinished = b.FinishOrder > 0;
            if (aFinished != bFinished) return aFinished;
            if (aFinished) return a.FinishOrder < b.FinishOrder;
            return a.Progress > b.Progress;
        }

        /// <summary>Fills <paramref name="result"/> with the indices of the top <paramref name="count"/> standings, best first.</summary>
        public static void PickTop(IReadOnlyList<RaceStanding> standings, int count, List<int> result)
        {
            result.Clear();
            for (int i = 0; i < standings.Count; i++)
            {
                int position = result.Count;
                while (position > 0 && IsAhead(standings[i], standings[result[position - 1]]))
                    position--;

                if (position >= count)
                    continue;
                result.Insert(position, i);
                if (result.Count > count)
                    result.RemoveAt(result.Count - 1);
            }
        }
    }
}
