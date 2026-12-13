using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour, IShieldReceiver
{
    [SerializeField, Min(1)] int maxShield = 100;
    [SerializeField, Min(0)] float hitProtection = 0.65f;

    float protectedUntil;
    public int Shield { get; private set; }
    public int MaxShield => maxShield;
    public bool Destroyed => Shield <= 0;
    public bool Protected => Time.time < protectedUntil;
    public event Action<Vector3> Hit;
    public event Action ShieldChanged;
    public event Action Died;

    void Awake() => ResetShield();

    public void ResetShield()
    {
        protectedUntil = 0f;
        Shield = maxShield;
        ShieldChanged?.Invoke();
    }

    public bool Restore(int amount)
    {
        if (amount <= 0 || Destroyed || Shield >= maxShield) return false;
        Shield += Mathf.Min(amount, maxShield - Shield);
        ShieldChanged?.Invoke();
        return true;
    }

    public void Protect(float seconds)
    {
        protectedUntil = Mathf.Max(protectedUntil, Time.time + seconds);
    }

    public bool TakeDamage(int amount, Vector3 contact)
    {
        if (amount <= 0 || Destroyed || Protected) return false;

        Shield = Mathf.Max(0, Shield - amount);
        Protect(hitProtection);
        ShieldChanged?.Invoke();
        Hit?.Invoke(contact);
        if (Destroyed) Died?.Invoke();
        return true;
    }
}
