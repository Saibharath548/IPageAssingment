using System;
using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Reusable health component for the player drone, enemy soldiers, and destructible targets.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool destroyOnDeath = true;

        [Header("Feedback")]
        [SerializeField] private GameObject deathVfxPrefab;
        [SerializeField] private AudioClip deathClip;
        [SerializeField] [Range(0f, 1f)] private float deathVolume = 0.8f;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public bool IsDead { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action<Health> OnDied;

        private void Awake()
        {
            CurrentHealth = maxHealth;
            IsDead = false;
        }

        public void SetMaxHealth(float newMaxHealth, bool resetCurrent = true)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            if (resetCurrent)
            {
                CurrentHealth = maxHealth;
                IsDead = false;
            }
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            if (IsDead)
                return;

            IsDead = true;

            if (deathVfxPrefab != null)
            {
                Instantiate(deathVfxPrefab, transform.position, Quaternion.identity);
            }

            if (deathClip != null)
            {
                AudioSource.PlayClipAtPoint(deathClip, transform.position, deathVolume);
            }

            OnDied?.Invoke(this);

            if (destroyOnDeath)
            {
                Destroy(gameObject);
            }
        }
    }
}

