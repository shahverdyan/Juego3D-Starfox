using System;
using UnityEngine;

[DisallowMultipleComponent]
public class EnemyHealth : MonoBehaviour
{
    [SerializeField, Min(1)] int maxHealth = 30;
    [Tooltip("Optional self-cleaning effect, spawned outside the enemy hierarchy.")]
    [SerializeField] ParticleSystem destructionEffect;

    public int Health { get; private set; }
    public bool Destroyed => Health <= 0;
    public event Action<Vector3> Hit;
    public event Action Died;

    void Awake() => Health = maxHealth;

    public bool TakeDamage(int amount, Vector3 contact)
    {
        if (amount <= 0 || Destroyed) return false;

        Health = Mathf.Max(0, Health - amount);
        Hit?.Invoke(contact);
        if (!Destroyed) return true;

        // Notify drops and other listeners while the enemy's transform is still available.
        Died?.Invoke();
        if (destructionEffect)
            Instantiate(destructionEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
        return true;
    }
}
