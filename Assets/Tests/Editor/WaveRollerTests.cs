using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public class WaveRollerTests
{
    // Returns the queued values in order, then keeps repeating the last one.
    private static Func<float> Queued(params float[] values)
    {
        int next = 0;
        return () => values[Math.Min(next++, values.Length - 1)];
    }

    private static Func<float> Seeded(int seed)
    {
        System.Random random = new System.Random(seed);
        return () => (float)random.NextDouble();
    }

    private readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    private UnitBase FakeUnit(string name)
    {
        GameObject go = new GameObject(name);
        spawned.Add(go);
        return go.AddComponent<UnitBase>();
    }

    private static LevelDefinition Def(params EnemyEntry[] enemies)
    {
        LevelDefinition def = new LevelDefinition
        {
            startBudget = 10,
            budgetGrowthPerWave = 4,
            budgetVariance = 0f,
            weightJitter = 0f,
        };
        def.enemies = new List<EnemyEntry>(enemies);
        return def;
    }

    private static EnemyEntry Enemy(int cost, float weight = 1f, int unlockWave = 1, float maxShare = 1f)
    {
        return new EnemyEntry { cost = cost, weight = weight, unlockWave = unlockWave, maxShare = maxShare };
    }

    private static int CountOf(List<int> rolled, int index)
    {
        int count = 0;
        foreach (int i in rolled) if (i == index) count++;
        return count;
    }

    [Test]
    public void Outcome_BeforeTheLastWave_IsNextWave()
    {
        Assert.AreEqual(WaveOutcome.NextWave, WaveRoller.Outcome(1, 4, 5, false, 5));
    }

    [Test]
    public void Outcome_LastWaveOfLevelOneOrTwo_IsLevelDone()
    {
        Assert.AreEqual(WaveOutcome.LevelDone, WaveRoller.Outcome(1, 5, 5, false, 5));
        Assert.AreEqual(WaveOutcome.LevelDone, WaveRoller.Outcome(2, 5, 5, false, 5));
    }

    [Test]
    public void Outcome_LastWaveOfLevelThree_IsWorldDone()
    {
        Assert.AreEqual(WaveOutcome.WorldDone, WaveRoller.Outcome(3, 5, 5, false, 5));
    }

    [Test]
    public void Outcome_Endless_LevelShopEveryNWaves()
    {
        Assert.AreEqual(WaveOutcome.LevelDone, WaveRoller.Outcome(3, 10, 5, true, 5));
        Assert.AreEqual(WaveOutcome.NextWave, WaveRoller.Outcome(3, 11, 5, true, 5));
    }

    [Test]
    public void Budget_NoVariance_IsStartPlusGrowthPerWave()
    {
        WaveRoller roller = new WaveRoller(Queued(0.5f));

        Assert.AreEqual(18, roller.Budget(Def(), 3, false));
    }

    [Test]
    public void Budget_Variance_SwingsBothWays()
    {
        LevelDefinition def = Def();
        def.budgetVariance = 0.1f;

        Assert.AreEqual(11, new WaveRoller(Queued(0.9999f)).Budget(def, 1, false));
        Assert.AreEqual(9, new WaveRoller(Queued(0f)).Budget(def, 1, false));
    }

    [Test]
    public void CycleSeconds_GrowsPerWave()
    {
        LevelDefinition def = Def();
        def.cycleSeconds = 10f;
        def.cycleSecondsPerWave = 2f;
        def.cycleLengthVariance = 0f;

        Assert.AreEqual(14f, new WaveRoller(Queued(0.5f)).CycleSeconds(def, 3), 0.0001f);
    }

    [Test]
    public void RollCycle_OneCostOneEnemy_SpendsTheWholeBudget()
    {
        List<int> rolled = new List<int>();

        new WaveRoller(Queued(0.5f)).RollCycle(Def(Enemy(1)), 1, false, rolled);

        Assert.AreEqual(10, rolled.Count);
    }

    [Test]
    public void RollCycle_NeverExceedsTheBudget_AcrossSeeds()
    {
        LevelDefinition def = Def(Enemy(1), Enemy(3), Enemy(4));
        def.budgetVariance = 0.2f;
        def.weightJitter = 0.3f;
        List<int> rolled = new List<int>();

        for (int seed = 0; seed < 50; seed++)
        {
            new WaveRoller(Seeded(seed)).RollCycle(def, 1, false, rolled);
            int spent = 0;
            foreach (int i in rolled) spent += def.enemies[i].cost;
            Assert.LessOrEqual(spent, 12, "seed " + seed); // 10 * (1 + 0.2)
        }
    }

    [Test]
    public void RollCycle_LockedEnemy_IsNeverPicked()
    {
        LevelDefinition def = Def(Enemy(1), Enemy(1, weight: 100f, unlockWave: 3));
        List<int> rolled = new List<int>();

        for (int seed = 0; seed < 20; seed++)
        {
            new WaveRoller(Seeded(seed)).RollCycle(def, 2, false, rolled);
            Assert.AreEqual(0, CountOf(rolled, 1), "seed " + seed);
        }
    }

    [Test]
    public void RollCycle_MaxShare_CapsAnEntrysSpend()
    {
        LevelDefinition def = Def(Enemy(1, weight: 100f, maxShare: 0.5f), Enemy(1));
        List<int> rolled = new List<int>();

        new WaveRoller(Seeded(3)).RollCycle(def, 1, false, rolled);

        Assert.LessOrEqual(CountOf(rolled, 0), 5);
        Assert.AreEqual(10, rolled.Count);
    }

    [Test]
    public void RollCycle_ZeroWeight_IsNeverPicked()
    {
        LevelDefinition def = Def(Enemy(1), Enemy(1, weight: 0f));
        List<int> rolled = new List<int>();

        new WaveRoller(Seeded(1)).RollCycle(def, 1, false, rolled);

        Assert.AreEqual(0, CountOf(rolled, 1));
    }

    [Test]
    public void RollCycle_SameSeed_SameList()
    {
        LevelDefinition def = Def(Enemy(1), Enemy(2), Enemy(3));
        def.budgetVariance = 0.2f;
        def.weightJitter = 0.3f;
        List<int> first = new List<int>();
        List<int> second = new List<int>();

        new WaveRoller(Seeded(7)).RollCycle(def, 4, false, first);
        new WaveRoller(Seeded(7)).RollCycle(def, 4, false, second);

        CollectionAssert.AreEqual(first, second);
    }

    [Test]
    public void GuaranteedFor_MiniBoss_FromItsWave_RepeatsOnlyWhenFlagged()
    {
        UnitBase repeating = FakeUnit("MiniRepeat");
        UnitBase once = FakeUnit("MiniOnce");
        LevelDefinition def = Def();
        def.miniBosses.Add(new GuaranteedSpawn { prefab = repeating, wave = 2, everyCycle = true });
        def.miniBosses.Add(new GuaranteedSpawn { prefab = once, wave = 2, everyCycle = false });
        List<UnitBase> result = new List<UnitBase>();

        WaveRoller.GuaranteedFor(def, 1, false, 0, result);
        Assert.AreEqual(0, result.Count);

        WaveRoller.GuaranteedFor(def, 2, false, 0, result);
        CollectionAssert.AreEquivalent(new[] { repeating, once }, result);

        WaveRoller.GuaranteedFor(def, 2, false, 3, result);
        CollectionAssert.AreEqual(new[] { repeating }, result);
    }

    [Test]
    public void GuaranteedFor_Boss_OnlyInTheFirstCycleOfItsWave()
    {
        UnitBase boss = FakeUnit("Boss");
        LevelDefinition def = Def();
        def.bosses.Add(new GuaranteedSpawn { prefab = boss, wave = 5 });
        List<UnitBase> result = new List<UnitBase>();

        WaveRoller.GuaranteedFor(def, 5, false, 0, result);
        CollectionAssert.AreEqual(new[] { boss }, result);

        WaveRoller.GuaranteedFor(def, 5, false, 1, result);
        Assert.AreEqual(0, result.Count);

        WaveRoller.GuaranteedFor(def, 4, false, 0, result);
        Assert.AreEqual(0, result.Count);
        Assert.IsTrue(WaveRoller.IsBossWave(def, 5, false));
    }

    [Test]
    public void GuaranteedFor_Endless_BossEveryNWaves()
    {
        UnitBase boss = FakeUnit("EndlessBoss");
        LevelDefinition def = Def();
        def.endlessBoss = boss;
        def.endlessBossEvery = 5;
        List<UnitBase> result = new List<UnitBase>();

        WaveRoller.GuaranteedFor(def, 10, true, 0, result);
        CollectionAssert.AreEqual(new[] { boss }, result);

        WaveRoller.GuaranteedFor(def, 11, true, 0, result);
        Assert.AreEqual(0, result.Count);
        Assert.IsFalse(WaveRoller.IsBossWave(def, 11, true));
    }

    [Test]
    public void VarianceAndJitter_RiseEveryFiveEndlessWaves()
    {
        LevelDefinition def = Def();
        def.budgetVariance = 0.1f;
        def.weightJitter = 0.2f;
        def.endlessVarianceStep = 0.05f;
        def.endlessJitterStep = 0.1f;

        Assert.AreEqual(0.1f, WaveRoller.Variance(def, 5, true), 0.0001f);
        Assert.AreEqual(0.15f, WaveRoller.Variance(def, 6, true), 0.0001f);
        Assert.AreEqual(0.2f, WaveRoller.Variance(def, 11, true), 0.0001f);
        Assert.AreEqual(0.1f, WaveRoller.Variance(def, 11, false), 0.0001f);
        Assert.AreEqual(0.3f, WaveRoller.Jitter(def, 6, true), 0.0001f);
    }
}
