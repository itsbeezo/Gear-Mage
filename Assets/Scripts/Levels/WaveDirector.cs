using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The wave module: loads levels, runs spawn cycles, pays bones, and decides what a fallen
// base means. Bases only report; GameManager only changes screens.
public class WaveDirector : MonoBehaviour
{
    public static WaveDirector instance { get; private set; }

    private const string LevelPathFormat = "Levels/World{0}_Level{1}";

    public Level CurrentLevel { get; private set; }

    private WaveRoller roller;
    private readonly List<int> rolled = new List<int>();
    private readonly List<UnitBase> guaranteed = new List<UnitBase>();
    private readonly List<UnitBase> budgetEnemies = new List<UnitBase>();
    private Coroutine cycles;

    private void Awake()
    {
        instance = this;
        // Random.value can return exactly 1; WaveRoller needs [0, 1).
        roller = new WaveRoller(() => Mathf.Min(Random.value, 0.9999999f));
    }

    // One level in memory at a time [R11]. The player base keeps its HP across levels [W7].
    // False if the level prefab is missing; the current level then stays as it is.
    public bool LoadLevel(int world, int level)
    {
        string path = string.Format(LevelPathFormat, world, level);
        Level prefab = Resources.Load<Level>(path);
        if (prefab == null)
        {
            Debug.LogError("WaveDirector: no Level prefab at Resources/" + path);
            return false;
        }

        float carriedPlayerHp = -1f;
        if (CurrentLevel != null)
        {
            carriedPlayerHp = CurrentLevel.playerBase.GetCurrentHP();
            Destroy(CurrentLevel.gameObject);
            StartCoroutine(UnloadUnusedAssetsNextFrame());
        }

        CurrentLevel = Instantiate(prefab);
        if (carriedPlayerHp > 0f)
        {
            CurrentLevel.playerBase.SetHP(Mathf.Min(carriedPlayerHp, CurrentLevel.playerBase.GetMaxHP()));
        }
        return true;
    }

    // GameManager, on entering the Wave state (after UnitManager.OnNextWave reset the bases).
    public void BeginWave()
    {
        StopWave();
        RunData run = RunManager.instance.Current;
        LevelDefinition def = CurrentLevel.definition;

        BaseBase enemyBase = CurrentLevel.enemyBase;
        enemyBase.SetMaxHP(def.EnemyBaseHp(enemyBase.BaseMaxHP, run.wave)); // only the enemy base scales [W7]

        budgetEnemies.Clear();
        cycles = StartCoroutine(RunCycles(def, run.wave, run.endless));
    }

    public void StopWave()
    {
        if (cycles == null) return;
        StopCoroutine(cycles);
        cycles = null;
    }

    // BaseBase.DestroySelf. A level ends only when a base falls [W2].
    public void BaseDestroyed(bool enemyBase)
    {
        // Both bases can fall in one physics step: only the first counts, so a lost wave pays nothing.
        if (GameManager.instance.GetState() != GameManager.State.Wave) return;

        StopWave();
        if (!enemyBase)
        {
            GameManager.instance.WaveLost();
            return;
        }

        RunData run = RunManager.instance.Current;
        LevelDefinition def = CurrentLevel.definition;
        CurrencyManager.instance.AddBone(def.BonesForWave(run.wave)); // paid right away [R12, W8]

        WaveOutcome outcome = WaveRoller.Outcome(run.level, run.wave, def.waveCount, run.endless, def.endlessShopEvery);
        if (outcome != WaveOutcome.NextWave && !run.endless)
        {
            CurrencyManager.instance.AddBone(def.levelClearBones);
        }
        if (outcome == WaveOutcome.WorldDone)
        {
            RunManager.instance.UnlockWorld(run.world + 1); // permanent [R14]
        }

        GameManager.instance.WaveWon(outcome);
    }

    private IEnumerator RunCycles(LevelDefinition def, int wave, bool endless)
    {
        bool bossWave = WaveRoller.IsBossWave(def, wave, endless);

        for (int cycle = 0; ; cycle++)
        {
            WaveRoller.GuaranteedFor(def, wave, endless, cycle, guaranteed);
            foreach (UnitBase unit in guaranteed)
            {
                SpawnEnemy(unit, false); // outside the budget and the alive cap [W10]
            }

            roller.RollCycle(def, wave, endless, rolled);
            float cycleLength = roller.CycleSeconds(def, wave);

            if (rolled.Count == 0)
            {
                yield return new WaitForSeconds(cycleLength);
            }
            else
            {
                // One rolled list spread over the cycle [W6].
                WaitForSeconds gap = new WaitForSeconds(cycleLength / rolled.Count);
                for (int i = 0; i < rolled.Count; i++)
                {
                    while (def.aliveEnemyCap > 0 && AliveBudgetEnemies() >= def.aliveEnemyCap)
                    {
                        yield return null;
                    }
                    SpawnEnemy(def.enemies[rolled[i]].prefab, true);
                    yield return gap;
                }
            }

            // A boss wave stops repeating once the boss is out [W10].
            if (!def.repeatCycles || bossWave) yield break;

            yield return new WaitForSeconds(def.breakSeconds); // no-spawn break [W3]
        }
    }

    private void SpawnEnemy(UnitBase prefab, bool countsTowardCap)
    {
        if (prefab == null) return;

        UnitBase unit = UnitManager.instance.SpawnEnemy(prefab);
        if (countsTowardCap) budgetEnemies.Add(unit);
    }

    private int AliveBudgetEnemies()
    {
        for (int i = budgetEnemies.Count - 1; i >= 0; i--)
        {
            if (budgetEnemies[i] == null) budgetEnemies.RemoveAt(i);
        }
        return budgetEnemies.Count;
    }

    private IEnumerator UnloadUnusedAssetsNextFrame()
    {
        yield return null; // Destroy is applied at the end of the frame
        yield return Resources.UnloadUnusedAssets();
    }
}
