using System.Reflection;
using UnityEngine;

// Edit mode never runs Awake, so freshly added PlayerHealth/EnemyHealth start at 0 (destroyed).
public static class TestUtil
{
    public static T Awake<T>(T component) where T : Component
    {
        typeof(T).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            ?.Invoke(component, null);
        return component;
    }

    public static GameObject AliveShip(string name = "Ship")
    {
        var ship = new GameObject(name);
        Awake(ship.AddComponent<PlayerHealth>());
        return ship;
    }
}
