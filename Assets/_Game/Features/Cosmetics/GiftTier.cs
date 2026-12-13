using System;

namespace MarbleRush.Features.Cosmetics
{
    /// <summary>The size class of a gift, set by its total coins (requirements §9). Decides how big the effect is.</summary>
    public enum GiftTier
    {
        Small = 0,
        Medium = 1,
        Large = 2,
    }

    /// <summary>Coin limits of the Gift Tiers. Defaults: Small 1–9, Medium 10–99, Large 100+.</summary>
    public readonly struct GiftTierRules
    {
        public int MediumFrom { get; }
        public int LargeFrom { get; }

        public GiftTierRules(int mediumFrom, int largeFrom)
        {
            if (mediumFrom < 1 || largeFrom <= mediumFrom)
                throw new ArgumentException("Tier limits must satisfy 1 <= mediumFrom < largeFrom.");
            MediumFrom = mediumFrom;
            LargeFrom = largeFrom;
        }

        public static GiftTierRules Default => new GiftTierRules(10, 100);

        public GiftTier Classify(int totalCoins) =>
            totalCoins >= LargeFrom ? GiftTier.Large
            : totalCoins >= MediumFrom ? GiftTier.Medium
            : GiftTier.Small;
    }
}
