using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Rigidbody-driven missile fired by the drone. Explodes on impact and destroys enemies or targets.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Missile : MonoBehaviour
    {
        [Header("Flight & Damage")]
        [SerializeField] private float speed = 42f;
        [SerializeField] private float lifeTime = 5f;
        [SerializeField] private float damage = 100f;
        [SerializeField] private float explosionRadius = 3.5f;

        [Header("Effects")]
        [SerializeField] private GameObject explosionVfxPrefab;
        [SerializeField] private AudioClip explosionClip;
        [SerializeField] [Range(0f, 1f)] private float explosionVolume = 0.85f;

        private Rigidbody rb;
        private GameObject owner;
        private bool hasExploded;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void Initialize(GameObject shooter)
        {
            owner = shooter;
            if (owner != null)
            {
                Collider missileCollider = GetComponent<Collider>();
                if (missileCollider != null)
                {
                    foreach (Collider ownerCol in owner.GetComponentsInChildren<Collider>())
                    {
                        if (!ownerCol.isTrigger)
                        {
                            Physics.IgnoreCollision(missileCollider, ownerCol);
                        }
                    }
                }
            }

            rb.linearVelocity = transform.forward * speed;
            Destroy(gameObject, lifeTime);
        }

        private void Start()
        {
            if (rb.linearVelocity.sqrMagnitude < 0.01f)
            {
                rb.linearVelocity = transform.forward * speed;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasExploded)
                return;

            if (owner != null && collision.transform.IsChildOf(owner.transform))
                return;

            Explode(collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position, collision.collider);
        }

        private void Explode(Vector3 impactPoint, Collider directHit)
        {
            hasExploded = true;

            if (explosionVfxPrefab != null)
            {
                Instantiate(explosionVfxPrefab, impactPoint, Quaternion.identity);
            }

            if (explosionClip != null)
            {
                AudioSource.PlayClipAtPoint(explosionClip, impactPoint, explosionVolume);
            }

            if (directHit != null)
            {
                ApplyImpactToCollider(directHit);
            }

            if (explosionRadius > 0f)
            {
                Collider[] hits = Physics.OverlapSphere(impactPoint, explosionRadius);
                foreach (Collider hit in hits)
                {
                    if (hit == directHit || hit.isTrigger)
                        continue;

                    ApplyImpactToCollider(hit);
                }
            }

            Destroy(gameObject);
        }

        private void ApplyImpactToCollider(Collider col)
        {
            if (col == null || col.CompareTag("Player"))
                return;

            Health health = col.GetComponentInParent<Health>();
            if (health != null && !health.IsDead)
            {
                health.TakeDamage(damage);
                return;
            }

            if (col.CompareTag("Target"))
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.NotifyTargetDestroyed();
                }
                Destroy(col.gameObject);
            }
        }
    }
}

