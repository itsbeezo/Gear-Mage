using UnityEngine;

// Owns the screen state. Every screen button's Inspector OnClick calls one method below,
// named after the button; the method does the button's work and calls SetState [S1].
// SetState calls UIManager.ApplyState once per change [S3].
public class GameManager : MonoBehaviour
{
    public static GameManager instance { get; private set; }

    public enum State
    {
        LobbyPlay,
        LobbyUpgrade,
        LobbyPermShop,
        PreLevel,
        Wave,
        WaveShop,
        LevelVictory,
        LevelShop,
        Defeat,
        WorldComplete,
    }

    private State state = State.LobbyPlay;
    private int selectedWorld = 1;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        UIManager.instance.ApplyState(state);
        UIManager.instance.ShowSelectedWorld(selectedWorld);
    }

    public State GetState()
    {
        return state;
    }

    // ---- Inspector OnClick targets, one per button. Each does its own work, then SetState. ----

    public void PlayTabButton()
    {
        SetState(State.LobbyPlay);
    }

    public void UpgradeTabButton()
    {
        SetState(State.LobbyUpgrade);
    }

    public void PermShopTabButton()
    {
        SetState(State.LobbyPermShop);
    }

    // World select on the Play tab [S10, R14]. Wired with the world number as the int argument.
    // Locked worlds are greyed out by UIManager; the check also blocks a click that slips through.
    public void WorldButton(int world)
    {
        if (!RunManager.instance.Progress.IsWorldUnlocked(world)) return;

        selectedWorld = world;
        UIManager.instance.ShowSelectedWorld(world);
    }

    // Lobby Play tab: level 1, wave 1 of the chosen world.
    public void StartButton()
    {
        RunManager.instance.StartRun(selectedWorld);
        RunData run = RunManager.instance.Current;
        if (!WaveDirector.instance.LoadLevel(run.world, run.level)) return;
        EnterWave();
    }

    // Pre-level: first wave of the next level. Endless keeps counting waves across its level shops [R15].
    public void ContinueButton()
    {
        // Greyed out while the tray holds gears [G3, R20]; this also blocks a click that slips through.
        if (ShopManager.instance != null && !ShopManager.instance.IsTrayEmpty) return;

        RunData run = RunManager.instance.Current;
        run.wave = run.endless ? run.wave + 1 : 1;
        UnitManager.instance.OnNextWave();
        EnterWave();
    }

    public void NextWaveButton()
    {
        RunManager.instance.Current.wave++;
        UnitManager.instance.OnNextWave();
        EnterWave();
    }

    public void ContinueToShopButton()
    {
        WaveShopManager.instance.RollLevelShop();
        SetState(State.LevelShop);
    }

    // World complete: keep the same build in endless mode [R10, R15].
    public void EndlessButton()
    {
        RunManager.instance.Current.endless = true;
        WaveShopManager.instance.RollLevelShop();
        SetState(State.LevelShop);
    }

    // Keeps bones and world unlocks; gold, board, run gears, in-run upgrades are dropped [R13].
    public void TakeWinningsButton()
    {
        RunManager.instance.EndRun();
    }

    public void DefeatContinueButton()
    {
        RunManager.instance.EndRun();
    }

    // ---- Direct calls from other modules ----

    // ShopManager.BackToGame (the level shop's Return button keeps its shop target [S2]).
    // Loads the next level, except in endless, which stays on the current map [R15].
    public void LeaveLevelShop()
    {
        RunData run = RunManager.instance.Current;
        if (!run.endless)
        {
            if (!WaveDirector.instance.LoadLevel(run.world, run.level + 1)) return;
            run.NextLevel();
            RunManager.instance.UpdateWaveDisplay();
        }
        UnitManager.instance.OnNextWave();
        SetState(State.PreLevel);
    }

    // WaveDirector.BaseDestroyed, after it paid the wave's bones.
    public void WaveWon(WaveOutcome outcome)
    {
        if (state != State.Wave) return;

        if (outcome == WaveOutcome.WorldDone)
        {
            SetState(State.WorldComplete);
        }
        else if (outcome == WaveOutcome.LevelDone)
        {
            SetState(State.LevelVictory);
        }
        else
        {
            WaveShopManager.instance.RollWaveShop();
            SetState(State.WaveShop);
        }
    }

    // WaveDirector.BaseDestroyed.
    public void WaveLost()
    {
        if (state != State.Wave) return;
        SetState(State.Defeat);
    }

    // Every way into a wave ends here: screens first, then the spawn cycles.
    private void EnterWave()
    {
        RunManager.instance.UpdateWaveDisplay();
        SetState(State.Wave);
        WaveDirector.instance.BeginWave();
    }

    private void SetState(State next)
    {
        state = next;
        UIManager.instance.ApplyState(state);
    }
}
