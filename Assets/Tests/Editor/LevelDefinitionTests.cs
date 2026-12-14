using NUnit.Framework;

public class LevelDefinitionTests
{
    [Test]
    public void BonesForWave_GrowsWithEachWave()
    {
        LevelDefinition def = new LevelDefinition { bonesPerWave = 5, bonesPerWaveGrowth = 2 };

        Assert.AreEqual(5, def.BonesForWave(1));
        Assert.AreEqual(13, def.BonesForWave(5));
    }

    [Test]
    public void BonesForWave_NeverNegative()
    {
        LevelDefinition def = new LevelDefinition { bonesPerWave = 1, bonesPerWaveGrowth = -5 };

        Assert.AreEqual(0, def.BonesForWave(3));
    }

    [Test]
    public void EnemyBaseHp_GrowsPerWave()
    {
        LevelDefinition def = new LevelDefinition { enemyBaseHpGrowthPerWave = 0.25f };

        Assert.AreEqual(200f, def.EnemyBaseHp(200f, 1));
        Assert.AreEqual(300f, def.EnemyBaseHp(200f, 3));
    }
}
