using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Automatically destroys a spawned VFX GameObject after a fixed lifetime.
    /// </summary>
    public class AutoDestroyVfx : MonoBehaviour
    {
        [SerializeField] private float lifetime = 2.5f;

        private void Start()
        {
            Destroy(gameObject, lifetime);
        }
    }
}

