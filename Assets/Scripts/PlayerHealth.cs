using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] int maxShield = 100;
    [SerializeField, Min(0)] float hitProtection = 0.65f;

    float protectedUntil;
    public int Shield { get; private set; }
    public int MaxShield => maxShield;
    public bool Destroyed => Shield <= 0;
    public bool Protected => Time.time < protectedUntil;
    public event Action<Vector3> Hit;
    public event Action Died;

    void Awake() => Shield = maxShield;

    public void Protect(float seconds)
    {
        protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);
    }

    public bool TakeDamage(int amount, Vector3 contact)
    {
        if (amount <= 0 || Destroyed || Protected) return false;

        Shield = Mathf.Max(0, Shield - amount);
        Protect(hitProtection);
        Hit?.Invoke(contact);
        if (Destroyed) Died?.Invoke();
        return true;
    }
}
