using System;
using System.Collections.Generic;

// How a won wave ends [R10, R15].
public enum WaveOutcome
{
    NextWave,
    LevelDone,
    WorldDone,
}

// The wave rules: what spawns in one cycle [W1, W4, W5, W10] and how a won wave ends. Plain C# with an
// injected random source [W9]. Randomness in two places: the budget (± variance) and per-cycle weight
// jitter. Endless raises both every 5 waves.
public class WaveRoller
{
    public const int LevelsPerWorld = 3;

    private readonly Func<float> random01;
    private readonly List<int> affordable = new List<int>();
    private readonly List<float> weights = new List<float>();
    private readonly List<int> spent = new List<int>();

    // random01 returns a uniform value in [0, 1).
    public WaveRoller(Func<float> random01)
    {
        this.random01 = random01;
    }

    public static WaveOutcome Outcome(int level, int wave, int waveCount, bool endless, int endlessShopEvery)
    {
        if (endless)
        {
            return endlessShopEvery > 0 && wave % endlessShopEvery == 0 ? WaveOutcome.LevelDone : WaveOutcome.NextWave;
        }
        if (wave < waveCount) return WaveOutcome.NextWave;
        return level >= LevelsPerWorld ? WaveOutcome.WorldDone : WaveOutcome.LevelDone;
    }

    public int Budget(LevelDefinition def, int wave, bool endless)
    {
        float planned = def.startBudget + def.budgetGrowthPerWave * (wave - 1);
        float swing = (random01() * 2f - 1f) * Variance(def, wave, endless);
        return Math.Max(0, (int)Math.Round(planned * (1f + swing)));
    }

    // Cycle length varies per wave [W6].
    public float CycleSeconds(LevelDefinition def, int wave)
    {
        float planned = def.cycleSeconds + def.cycleSecondsPerWave * (wave - 1);
        float swing = (random01() * 2f - 1f) * def.cycleLengthVariance;
        return Math.Max(1f, planned * (1f + swing));
    }

    public static float Variance(LevelDefinition def, int wave, bool endless)
    {
        return def.budgetVariance + EndlessSteps(wave, endless) * def.endlessVarianceStep;
    }

    public static float Jitter(LevelDefinition def, int wave, bool endless)
    {
        return def.weightJitter + EndlessSteps(wave, endless) * def.endlessJitterStep;
    }

    // Fills result with indices into def.enemies, one per enemy, picked by weight among the affordable,
    // unlocked types until the budget is spent. Guaranteed spawns are separate (GuaranteedFor).
    public void RollCycle(LevelDefinition def, int wave, bool endless, List<int> result)
    {
        result.Clear();
        int budget = Budget(def, wave, endless);
        float jitter = Jitter(def, wave, endless);

        weights.Clear();
        spent.Clear();
        foreach (EnemyEntry entry in def.enemies)
        {
            bool unlocked = wave >= entry.unlockWave && entry.cost > 0;
            float weight = unlocked ? Math.Max(0f, entry.weight * (1f + (random01() * 2f - 1f) * jitter)) : 0f;
            weights.Add(weight);
            spent.Add(0);
        }

        int remaining = budget;
        while (true)
        {
            affordable.Clear();
            float total = 0f;
            for (int i = 0; i < def.enemies.Count; i++)
            {
                EnemyEntry entry = def.enemies[i];
                if (weights[i] <= 0f || entry.cost > remaining) continue;
                if (entry.maxShare < 1f && spent[i] + entry.cost > entry.maxShare * budget) continue;

                affordable.Add(i);
                total += weights[i];
            }
            if (affordable.Count == 0) return;

            float pick = random01() * total;
            int chosen = affordable[affordable.Count - 1];
            foreach (int i in affordable)
            {
                pick -= weights[i];
                if (pick < 0f)
                {
                    chosen = i;
                    break;
                }
            }

            result.Add(chosen);
            spent[chosen] += def.enemies[chosen].cost;
            remaining -= def.enemies[chosen].cost;
        }
    }

    // Spawns outside the budget and the alive cap for one cycle [W10]: mini bosses from their wave on
    // (every cycle if flagged), bosses in the first cycle of their wave, endless bosses every N waves.
    public static void GuaranteedFor(LevelDefinition def, int wave, bool endless, int cycleIndex, List<UnitBase> result)
    {
        result.Clear();

        foreach (GuaranteedSpawn miniBoss in def.miniBosses)
        {
            if (miniBoss.prefab != null && wave >= miniBoss.wave && (cycleIndex == 0 || miniBoss.everyCycle))
            {
                result.Add(miniBoss.prefab);
            }
        }

        if (cycleIndex != 0) return;

        if (endless)
        {
            if (IsBossWave(def, wave, true)) result.Add(def.endlessBoss);
            return;
        }

        foreach (GuaranteedSpawn boss in def.bosses)
        {
            if (boss.prefab != null && boss.wave == wave) result.Add(boss.prefab);
        }
    }

    // A boss wave stops repeating cycles once its boss has spawned [W10].
    public static bool IsBossWave(LevelDefinition def, int wave, bool endless)
    {
        if (endless)
        {
            return def.endlessBoss != null && def.endlessBossEvery > 0 && wave % def.endlessBossEvery == 0;
        }

        foreach (GuaranteedSpawn boss in def.bosses)
        {
            if (boss.prefab != null && boss.wave == wave) return true;
        }
        return false;
    }

    private static int EndlessSteps(int wave, bool endless)
    {
        return endless ? Math.Max(0, (wave - 1) / 5) : 0;
    }
}
