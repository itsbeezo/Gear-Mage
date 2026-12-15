using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Pins team and role on every unit prefab [R22]. Both enums default to Player/Melee, so a forgotten
// field would turn an enemy into a player unit.
public class UnitPrefabIdentityTests
{
    [TestCase("Assets/Prefabs/Units/Player/UnitPlayerSoldier.prefab", UnitTeam.Player, UnitRole.Melee)]
    [TestCase("Assets/Prefabs/Units/Player/UnitPayerTank.prefab", UnitTeam.Player, UnitRole.Tank)]
    [TestCase("Assets/Prefabs/Units/Player/UnitPlayerArcher.prefab", UnitTeam.Player, UnitRole.Archer)]
    [TestCase("Assets/Prefabs/Units/Enemy/UnitEnemySoldier.prefab", UnitTeam.Enemy, UnitRole.Melee)]
    [TestCase("Assets/Prefabs/Units/Enemy/UnitEnemyTank.prefab", UnitTeam.Enemy, UnitRole.Tank)]
    [TestCase("Assets/Prefabs/Units/Enemy/UnitEnemyArcher.prefab", UnitTeam.Enemy, UnitRole.Archer)]
    public void UnitPrefab_HasTeamAndRole(string prefabPath, UnitTeam team, UnitRole role)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Assert.IsNotNull(prefab, "Prefab not found at " + prefabPath);

        UnitBase unit = prefab.GetComponent<UnitBase>();
        Assert.AreEqual(team, unit.Team, prefabPath);
        Assert.AreEqual(role, unit.Role, prefabPath);
    }
}
