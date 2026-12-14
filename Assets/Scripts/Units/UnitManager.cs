using System.Collections.Generic;
using UnityEngine;

public class UnitManager : MonoBehaviour
{
    public static UnitManager instance { get; private set; }
    [Tooltip("Player units spawned by gears, by index: 0 Soldier, 2 Tank, 4 Archer (see GearRotate). Enemy units come from each level's LevelDefinition.")]
    [SerializeField] List<UnitBase> UnitList;
    private bool unitsCanMove = true;
    private UnitBase[] currentUnits;
    public int totalUnitsalive;

    private void Awake()
    {
        instance = this;
    }
    // gearBonus: the stat bonus of the gear chain that produced this unit. UnitBase.Start adds it.
    public void SpawnUnit(int unitIndex, Vector3 spawnPosition, StatBlock gearBonus)
    {
        UnitBase unit = Instantiate(UnitList[unitIndex], spawnPosition, Quaternion.identity);
        unit.SetGearBonus(gearBonus);
        totalUnitsalive += 1;
    }
    // WaveDirector.
    public UnitBase SpawnEnemy(UnitBase prefab)
    {
        return Instantiate(prefab, GetEnemySpawnPoint().transform.position, Quaternion.identity);
    }
    public void OnNextWave()
    {
        currentUnits = FindObjectsByType<UnitBase>();
        for (int i = 0; i < currentUnits.Length; i++)
        {
            currentUnits[i].DestroySelf();
        }
        PlayerBase.instance.gameObject.SetActive(true);
        EnemyBase.instance.gameObject.SetActive(true);
        // The player base keeps its damage between waves [W7]; only the enemy base resets.
        EnemyBase.instance.GetComponent<BaseBase>().SetHPToMax();
        SetUnitsCanMove(true);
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
