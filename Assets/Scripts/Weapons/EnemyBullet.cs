using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Projectile fired by enemy soldiers toward the player drone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyBullet : MonoBehaviour
    {
        [SerializeField] private float speed = 34f;
        [SerializeField] private float damage = 12f;
        [SerializeField] private float lifeTime = 4f;
        [SerializeField] private GameObject hitVfxPrefab;

        private Rigidbody rb;
        private GameObject owner;
        private bool hasHit;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void Initialize(GameObject shooter, Vector3 direction)
        {
            owner = shooter;
            if (owner != null)
            {
                Collider bulletCollider = GetComponent<Collider>();
                if (bulletCollider != null)
                {
                    foreach (Collider ownerCol in owner.GetComponentsInChildren<Collider>())
                    {
                        if (!ownerCol.isTrigger)
                        {
                            Physics.IgnoreCollision(bulletCollider, ownerCol);
                        }
                    }
                }
            }

            Vector3 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(dir);
            rb.linearVelocity = dir * speed;
            Destroy(gameObject, lifeTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasHit || other.isTrigger)
                return;

            if (owner != null && other.transform.IsChildOf(owner.transform))
                return;

            hasHit = true;

            if (other.CompareTag("Player"))
            {
                Health playerHealth = other.GetComponentInParent<Health>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(damage);
                }
            }

            if (hitVfxPrefab != null)
            {
                Instantiate(hitVfxPrefab, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }
    }
}

