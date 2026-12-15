using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class UnitTargetingTests
{
    private readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        spawned.Clear();
    }

    private UnitBase UnitAt(float x, float y)
    {
        GameObject go = new GameObject("Unit");
        go.transform.position = new Vector3(x, y, 0f);
        spawned.Add(go);
        return go.AddComponent<UnitBase>();
    }

    [Test]
    public void Closest_NoCandidates_ReturnsNull()
    {
        Assert.IsTrue(UnitBase.Closest(Vector2.zero, new List<UnitBase>()) == null);
    }

    [Test]
    public void Closest_PicksTheNearest_NotTheLastInRange()
    {
        UnitBase near = UnitAt(1f, 0f);
        UnitBase far = UnitAt(5f, 0f);
        UnitBase middle = UnitAt(3f, 0f);

        UnitBase result = UnitBase.Closest(Vector2.zero, new List<UnitBase> { near, far, middle });

        Assert.AreSame(near, result);
    }

    [Test]
    public void Closest_FarAwayCandidate_IsStillFound()
    {
        UnitBase far = UnitAt(50f, 0f);

        Assert.AreSame(far, UnitBase.Closest(Vector2.zero, new List<UnitBase> { far }));
    }

    [Test]
    public void Closest_SkipsDestroyedCandidates()
    {
        UnitBase destroyed = UnitAt(1f, 0f);
        UnitBase alive = UnitAt(4f, 0f);
        List<UnitBase> candidates = new List<UnitBase> { destroyed, alive };
        Object.DestroyImmediate(destroyed.gameObject);

        Assert.AreSame(alive, UnitBase.Closest(Vector2.zero, candidates));
    }
}
