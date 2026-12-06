using UnityEngine;
using UnityEngine.AI;

namespace DroneCombat
{
    /// <summary>
    /// Enemy soldier AI that patrols waypoints via NavMesh and stops to aim and shoot when the drone enters detection range.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("Patrol")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float waypointTolerance = 1.2f;
        [SerializeField] private float patrolWaitTime = 0.75f;

        [Header("Detection & Combat")]
        [SerializeField] private float detectionRange = 26f;
        [SerializeField] private float turnSpeed = 7f;
        [SerializeField] private float fireInterval = 1.1f;
        [SerializeField] private Transform eyePoint;
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private EnemyBullet bulletPrefab;

        [Header("Effects")]
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip shootClip;

        private NavMeshAgent agent;
        private Health health;
        private Transform detectedDrone;
        private bool droneInZone;
        private int currentWaypointIndex;
        private float waitTimer;
        private float nextFireTime;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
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

        private void Start()
        {
            SphereCollider zone = GetComponent<SphereCollider>();
            if (zone != null && zone.isTrigger)
            {
                zone.radius = detectionRange;
            }

            if (waypoints != null && waypoints.Length > 0 && agent.isOnNavMesh)
            {
                agent.SetDestination(waypoints[0].position);
            }
        }

        private void Update()
        {
            if (health != null && health.IsDead)
                return;

            if (CanEngageDrone())
            {
                EngageDrone();
            }
            else
            {
                Patrol();
            }
        }

        public void SetWaypoints(Transform[] patrolWaypoints)
        {
            waypoints = patrolWaypoints;
            currentWaypointIndex = 0;
            if (agent != null && agent.isOnNavMesh && waypoints != null && waypoints.Length > 0)
            {
                agent.SetDestination(waypoints[0].position);
            }
        }

        private bool CanEngageDrone()
        {
            if (!droneInZone || detectedDrone == null)
            {
                if (detectedDrone == null)
                {
                    GameObject player = GameObject.FindGameObjectWithTag("Player");
                    if (player != null && Vector3.Distance(transform.position, player.transform.position) <= detectionRange)
                    {
                        detectedDrone = player.transform;
                        droneInZone = true;
                    }
                    else
                    {
                        return false;
                    }
                }
                else
                {
                    return false;
                }
            }

            float dist = Vector3.Distance(transform.position, detectedDrone.position);
            if (dist > detectionRange * 1.1f)
            {
                droneInZone = false;
                return false;
            }

            Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.5f;
            Vector3 toDrone = detectedDrone.position - origin;
            if (Physics.Raycast(origin, toDrone.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.transform.CompareTag("Player") || hit.transform.IsChildOf(detectedDrone);
            }

            return true;
        }

        private void EngageDrone()
        {
            if (agent.isOnNavMesh && !agent.isStopped)
            {
                agent.isStopped = true;
            }

            Vector3 flatDirection = detectedDrone.position - transform.position;
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatDirection.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            if (weaponPivot != null)
            {
                Vector3 aimDir = detectedDrone.position - weaponPivot.position;
                if (aimDir.sqrMagnitude > 0.001f)
                {
                    Quaternion aimRot = Quaternion.LookRotation(aimDir.normalized);
                    weaponPivot.rotation = Quaternion.Slerp(weaponPivot.rotation, aimRot, turnSpeed * 1.5f * Time.deltaTime);
                }
            }

            if (Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + fireInterval;
                FireAtDrone();
            }
        }

        private void FireAtDrone()
        {
            if (bulletPrefab == null || detectedDrone == null)
                return;

            Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : transform.position + transform.forward * 0.9f + Vector3.up * 1.35f;
            Vector3 aimDirection = (detectedDrone.position - spawnPos).normalized;

            EnemyBullet bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(aimDirection));
            bullet.Initialize(gameObject, aimDirection);

            if (muzzleFlash != null)
            {
                muzzleFlash.Play();
            }

            if (audioSource != null && shootClip != null)
            {
                audioSource.PlayOneShot(shootClip);
            }
        }

        private void Patrol()
        {
            if (agent.isOnNavMesh && agent.isStopped)
            {
                agent.isStopped = false;
            }

            if (waypoints == null || waypoints.Length == 0 || !agent.isOnNavMesh)
                return;

            if (!agent.pathPending && agent.remainingDistance <= waypointTolerance)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= patrolWaitTime)
                {
                    waitTimer = 0f;
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
                    if (waypoints[currentWaypointIndex] != null)
                    {
                        agent.SetDestination(waypoints[currentWaypointIndex].position);
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                detectedDrone = other.transform;
                droneInZone = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") && other.transform == detectedDrone)
            {
                droneInZone = false;
            }
        }

        private void HandleDied(Health _)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.NotifyEnemyDestroyed();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, detectionRange);

            if (waypoints == null || waypoints.Length < 2)
                return;

            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Transform next = waypoints[(i + 1) % waypoints.Length];
                if (next != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, next.position);
                }
            }
        }
    }
}

