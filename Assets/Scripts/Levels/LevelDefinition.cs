using System;
using System.Collections.Generic;
using UnityEngine;

// One enemy type a level's waves can buy [W4].
[Serializable]
public class EnemyEntry
{
    public UnitBase prefab;
    [Min(1)] public int cost = 1;
    [Min(0f)] public float weight = 1f;
    [Tooltip("First wave (1-based) this enemy can appear in.")]
    public int unlockWave = 1;
    [Range(0f, 1f)]
    [Tooltip("Largest share of one cycle's budget this enemy may use. 1 = no cap.")]
    public float maxShare = 1f;
}

// A spawn outside the budget and the alive cap [W10].
[Serializable]
public class GuaranteedSpawn
{
    public UnitBase prefab;
    [Tooltip("Mini boss: first wave it can appear in. Boss: the boss wave.")]
    public int wave = 1;
    [Tooltip("Mini bosses only: spawn again at the start of every cycle.")]
    public bool everyCycle;
}

// A level's wave budget settings and bones payouts [W1-W8]. Lives on the Level component of each level prefab.
// Gold is not here: it comes only from kills and damage to the enemy base [W8].
[Serializable]
public class LevelDefinition
{
    [Header("Waves")]
    public int waveCount = 5;

    [Header("Budget per cycle")]
    public int startBudget = 6;
    public int budgetGrowthPerWave = 3;
    [Range(0f, 1f)] public float budgetVariance = 0.1f;
    [Range(0f, 1f)] public float weightJitter = 0.15f;
    public List<EnemyEntry> enemies = new List<EnemyEntry>();

    [Header("Guaranteed spawns")]
    public List<GuaranteedSpawn> miniBosses = new List<GuaranteedSpawn>();
    public List<GuaranteedSpawn> bosses = new List<GuaranteedSpawn>();

    [Header("Cycles")]
    public float cycleSeconds = 12f;
    public float cycleSecondsPerWave = 1.5f;
    [Range(0f, 1f)] public float cycleLengthVariance = 0.15f;
    [Tooltip("No-spawn break between cycles [W3].")]
    public float breakSeconds = 4f;
    public bool repeatCycles = true;
    [Tooltip("Budget spawns wait while this many of them are alive. 0 = no cap.")]
    public int aliveEnemyCap = 12;

    [Header("Enemy base (only the enemy base scales) [W7]")]
    public float enemyBaseHpGrowthPerWave = 0.2f;

    [Header("Bones [R12, W8]")]
    public int bonesPerWave = 5;
    public int bonesPerWaveGrowth = 2;
    public int levelClearBones = 20;

    [Header("Endless (used on a world's last level) [R15, W5]")]
    public int endlessShopEvery = 5;
    public int endlessBossEvery = 5;
    public UnitBase endlessBoss;
    public float endlessVarianceStep = 0.05f;
    public float endlessJitterStep = 0.05f;

    public int BonesForWave(int wave)
    {
        return Math.Max(0, bonesPerWave + bonesPerWaveGrowth * (wave - 1));
    }

    public float EnemyBaseHp(float baseHp, int wave)
    {
        return baseHp * (1f + enemyBaseHpGrowthPerWave * (wave - 1));
    }
}
