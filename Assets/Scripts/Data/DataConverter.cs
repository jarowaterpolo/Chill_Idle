using System.Linq;

public static class DataConverter
{
    public static SaveData ToSave(Data data)
    {
        return new SaveData
        {
            lastSaveUtcTicks = data.lastSaveUtcTicks,
            currentNotation = data.currentNotation,

            stars = data.stars.ToString("R"),
            baseStarGain = data.baseStarGain.ToString("R"),
            starGainMult = data.starGainMult.ToString("R"),
            starGainMultRate = data.starGainMultRate.ToString("R"),
            produceStarGainMult = data.produceStarGainMult,
            starPlanetGainIncrease = data.starPlanetGainIncrease.ToString("R"),
            totalStarGain = data.totalStarGain.ToString("R"),

            planets = data.planets.ToString("R"),
            planetStargainMult = data.planetStargainMult.ToString("R"),
            planetGainBonus = data.planetGainBonus.ToString("R"),
            planetGainMult = data.planetGainMult.ToString("R"),
            planetStarGainPower = data.planetStarGainPower.ToString("R"),
            nova = data.nova.ToString("R"),

            milestones = data.milestones,

            autobuyers = data.autobuyers.Select(b => new Autobuyer
            {
                type = b.type,
                isActive = b.isActive,
                buyAmount = b.buyAmount,
                buyDelay = b.buyDelay,
            }).ToArray(),
        };
    }
    public static Data FromSave(SaveData saveData)
    {
        Data data = new Data
        {
            lastSaveUtcTicks = saveData.lastSaveUtcTicks,
            currentNotation = saveData.currentNotation,

            stars = double.Parse(saveData.stars),
            baseStarGain = double.Parse(saveData.baseStarGain),
            starGainMult = double.Parse(saveData.starGainMult),
            starGainMultRate = double.Parse(saveData.starGainMultRate),
            produceStarGainMult = saveData.produceStarGainMult,
            starPlanetGainIncrease = double.Parse(saveData.starPlanetGainIncrease),
            totalStarGain = double.Parse(saveData.totalStarGain),

            planets = double.Parse(saveData.planets),
            planetStargainMult = double.Parse(saveData.planetStargainMult),
            planetGainBonus = double.Parse(saveData.planetGainBonus),
            planetGainMult = double.Parse(saveData.planetGainMult),
            planetStarGainPower = double.Parse(saveData.planetStarGainPower),
            nova = double.Parse(saveData.nova)
        };

        if (saveData.milestones != null)
        {
            System.Array.Copy(saveData.milestones, data.milestones,
                System.Math.Min(saveData.milestones.Length, data.milestones.Length));
        }

        if (saveData.autobuyers != null)
        {
            foreach (Autobuyer savedBuyer in saveData.autobuyers)
            {
                Autobuyer existing = data.autobuyers
                    .FirstOrDefault(b => b.type == savedBuyer.type);

                if (existing != null)
                {
                    existing.isActive = savedBuyer.isActive;
                    existing.buyAmount = savedBuyer.buyAmount;
                    existing.buyDelay = savedBuyer.buyDelay;
                }
            }
        }

        return data;
    }
}
