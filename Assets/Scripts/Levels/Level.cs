using UnityEngine;

// Root of a level prefab in Assets/Resources/Levels/World{w}_Level{l} [R11]:
// background and map art, both bases, spawn points, and the wave table.
public class Level : MonoBehaviour
{
    [Header("Objects inside this prefab")]
    public BaseBase playerBase;
    public BaseBase enemyBase;
    public Transform playerSpawnPoint;
    public Transform enemySpawnPoint;

    [Header("Waves and bones")]
    public LevelDefinition definition = new LevelDefinition();
}
