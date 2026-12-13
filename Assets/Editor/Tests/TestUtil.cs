using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public static class TestUtil
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    // Edit mode never runs Awake, so freshly added PlayerHealth/EnemyHealth start at 0 (destroyed).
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

    // Content hash of a file on disk: two builds that write the same bytes give the same hash.
    public static string Hash(string path)
    {
        using var sha = SHA1.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    public static GameObject LoadPrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab, path);
        return prefab;
    }

    // The object a serialized reference field points to, as the inspector sees it.
    public static UnityEngine.Object Ref(UnityEngine.Object target, string name) =>
        new SerializedObject(target).FindProperty(name).objectReferenceValue;

    public static object GetPrivate(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);

    public static void SetPrivate(object target, string name, object value) =>
        target.GetType().GetField(name, Private).SetValue(target, value);
}
