using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Handles firing missiles from the player drone on Spacebar press with audio and particle feedback.
    /// </summary>
    public class DroneWeapon : MonoBehaviour
    {
        [Header("Missile Setup")]
        [SerializeField] private Missile missilePrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float fireCooldown = 0.35f;
        [SerializeField] private float forwardPitchDownAngle = 8f;

        [Header("Audio & VFX")]
        [SerializeField] private AudioSource weaponAudioSource;
        [SerializeField] private AudioClip fireClip;
        [SerializeField] private ParticleSystem launchParticles;

        private float nextFireTime;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space) || (Input.GetKey(KeyCode.Space) && Time.time >= nextFireTime))
            {
                TryFireMissile();
            }
        }

        private void TryFireMissile()
        {
            if (Time.time < nextFireTime || missilePrefab == null)
                return;

            nextFireTime = Time.time + fireCooldown;

            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + transform.forward * 1.2f - Vector3.up * 0.3f;
            Quaternion spawnRot = firePoint != null
                ? firePoint.rotation
                : transform.rotation * Quaternion.Euler(forwardPitchDownAngle, 0f, 0f);

            Missile missile = Instantiate(missilePrefab, spawnPos, spawnRot);
            missile.Initialize(gameObject);

            if (launchParticles != null)
            {
                launchParticles.Play();
            }

            if (weaponAudioSource != null && fireClip != null)
            {
                weaponAudioSource.PlayOneShot(fireClip);
            }
        }
    }
}

