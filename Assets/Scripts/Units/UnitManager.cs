using System.Collections.Generic;
using UnityEngine;

public class UnitManager : MonoBehaviour
{
    public static UnitManager instance { get; private set; }
    [Tooltip("Player units spawned by gears, by index: 0 Soldier, 2 Tank, 4 Archer (see GearRotate). Enemy units come from each level's LevelDefinition.")]
    [SerializeField] List<UnitBase> UnitList;
    private bool unitsCanMove = true;
    private readonly List<UnitBase> playerUnits = new List<UnitBase>();
    private readonly List<UnitBase> enemyUnits = new List<UnitBase>();

    private void Awake()
    {
        instance = this;
    }
    // gearBonus: the stat bonus of the gear chain that produced this unit. UnitBase.Start adds it.
    public void SpawnUnit(int unitIndex, Vector3 spawnPosition, StatBlock gearBonus)
    {
        UnitBase unit = Instantiate(UnitList[unitIndex], spawnPosition, Quaternion.identity);
        unit.SetGearBonus(gearBonus);
    }
    // WaveDirector.
    public UnitBase SpawnEnemy(UnitBase prefab)
    {
        return Instantiate(prefab, GetEnemySpawnPoint().transform.position, Quaternion.identity);
    }
    public void OnNextWave()
    {
        ClearUnits(playerUnits);
        ClearUnits(enemyUnits);
        PlayerBase.instance.gameObject.SetActive(true);
        EnemyBase.instance.gameObject.SetActive(true);
        // The player base keeps its damage between waves [W7]; only the enemy base resets.
        WaveDirector.instance.CurrentLevel.enemyBase.SetHPToMax();
        SetUnitsCanMove(true);
    }
    // UnitBase.OnEnable / OnDisable: direct calls, no events.
    public void Register(UnitBase unit)
    {
        ListFor(unit.Team).Add(unit);
    }
    public void Unregister(UnitBase unit)
    {
        ListFor(unit.Team).Remove(unit);
    }
    // Read-only by convention: callers iterate, never modify.
    public List<UnitBase> OpponentsOf(UnitTeam team)
    {
        return team == UnitTeam.Player ? enemyUnits : playerUnits;
    }
    private List<UnitBase> ListFor(UnitTeam team)
    {
        return team == UnitTeam.Player ? playerUnits : enemyUnits;
    }
    // Wave reset: units vanish without paying gold (DestroySelf would pay for leftover enemies).
    // Destroy is deferred, so OnDisable removes them from the lists after the loop.
    private void ClearUnits(List<UnitBase> units)
    {
        for (int i = units.Count - 1; i >= 0; i--)
        {
            if (units[i] != null) Destroy(units[i].gameObject);
        }
    }
    public bool GetUnitsCanMove()
    {
        return unitsCanMove;
    }
    public void SetUnitsCanMove(bool newSet)
    {
        unitsCanMove = newSet;
    }
    public GameObject GetPlayerSpawnPoint()
    {
        return WaveDirector.instance.CurrentLevel.playerSpawnPoint.gameObject;
    }
    public GameObject GetEnemySpawnPoint()
    {
        return WaveDirector.instance.CurrentLevel.enemySpawnPoint.gameObject;
    }
}
