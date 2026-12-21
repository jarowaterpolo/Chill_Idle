using System;

public static class OfflineProgress
{
    // Keep long absences quick by grouping purchases into at most 10,000 steps.
    private const int MaximumSteps = 10000;

    public static void Apply(Data data, double seconds, double upgradeCost)
    {
        seconds = Math.Floor(seconds);
        if (seconds <= 0) return;

        bool hasAutobuyers = Array.Exists(data.autobuyers, buyer => buyer.isActive);
        if (!hasAutobuyers || double.IsPositiveInfinity(upgradeCost))
        {
            ProduceStars(data, seconds);
            return;
        }

        double stepSize = Math.Max(1, Math.Ceiling(seconds / MaximumSteps));
        double elapsed = 0;
        while (elapsed < seconds)
        {
            double next = Math.Min(seconds, elapsed + stepSize);
            ProduceStars(data, next - elapsed);

            foreach (Autobuyer buyer in data.autobuyers)
            {
                if (!buyer.isActive || buyer.buyDelay <= 0 || buyer.buyAmount <= 0) continue;

                double cycles = Math.Floor(next / buyer.buyDelay) - Math.Floor(elapsed / buyer.buyDelay);
                double purchases = cycles * buyer.buyAmount;
                if (upgradeCost > 0)
                    purchases = Math.Min(purchases, Math.Floor(data.stars / upgradeCost));
                if (purchases <= 0) continue;

                data.stars -= purchases * upgradeCost;
                switch (buyer.type)
                {
                    case AutobuyerType.StarGainAddition:
                        data.baseStarGain += purchases;
                        break;
                    case AutobuyerType.StarGainMultProducer:
                        data.produceStarGainMult = true;
                        data.starGainMultRate += purchases;
                        break;
                    case AutobuyerType.StarPlanetGain:
                        data.starPlanetGainIncrease += purchases;
                        break;
                }
            }

            elapsed = next;
        }
    }

    private static void ProduceStars(Data data, double seconds)
    {
        double rate = data.produceStarGainMult ? data.starGainMultRate : 0;
        double extraMultiplier = rate * seconds * (seconds - 1) / 2;
        data.stars += data.baseStarGain * data.planetStargainMult *
            (data.starGainMult * seconds + extraMultiplier);
        data.starGainMult += rate * seconds;
    }
}
