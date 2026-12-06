using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Simple destructible dummy target tagged "Target" that notifies GameManager on destruction.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DestructibleTarget : MonoBehaviour
    {
        private Health health;

        private void Awake()
        {
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.OnDied += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.OnDied -= HandleDied;
            }
        }

        private void HandleDied(Health _)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.NotifyTargetDestroyed();
            }
        }
    }
}

