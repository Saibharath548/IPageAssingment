using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Controls the player drone's 3D flight (WASD + Q/E + yaw), visual tilt, rotors, and hover audio/VFX.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DroneController : MonoBehaviour
    {
        [Header("Flight Movement")]
        [SerializeField] private float horizontalSpeed = 16f;
        [SerializeField] private float verticalSpeed = 10f;
        [SerializeField] private float acceleration = 8f;
        [SerializeField] private float yawSpeed = 110f;
        [SerializeField] private float mouseYawSensitivity = 2.5f;

        [Header("Flight Bounds")]
        [SerializeField] private float minAltitude = 1.5f;
        [SerializeField] private float maxAltitude = 30f;
        [SerializeField] private float arenaHalfExtent = 46f;

        [Header("Visuals & Rotors")]
        [SerializeField] private Transform visualModel;
        [SerializeField] private float maxTiltAngle = 18f;
        [SerializeField] private float tiltSmoothSpeed = 8f;
        [SerializeField] private Transform[] rotors;
        [SerializeField] private float rotorSpinSpeed = 1400f;

        [Header("Audio & Thruster VFX")]
        [SerializeField] private AudioSource hoverAudioSource;
        [SerializeField] private float minPitch = 0.85f;
        [SerializeField] private float maxPitch = 1.45f;
        [SerializeField] private ParticleSystem thrusterParticles;

        private Rigidbody rb;
        private Vector3 currentVelocity;
        private Vector2 moveInput;
        private float verticalInput;
        private float yawInput;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.freezeRotation = true;
            rb.linearDamping = 2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void Start()
        {
            if (hoverAudioSource != null && hoverAudioSource.clip != null && !hoverAudioSource.isPlaying)
            {
                hoverAudioSource.loop = true;
                hoverAudioSource.Play();
            }

            if (thrusterParticles != null && !thrusterParticles.isPlaying)
            {
                thrusterParticles.Play();
            }
        }

        private void Update()
        {
            ReadInput();
            UpdateRotors();
            UpdateVisualTilt();
            UpdateHoverAudio();
        }

        private void FixedUpdate()
        {
            ApplyRotation();
            ApplyMovement();
            ClampPosition();
        }

        private void ReadInput()
        {
            float forward = 0f;
            if (Input.GetKey(KeyCode.W)) forward += 1f;
            if (Input.GetKey(KeyCode.S)) forward -= 1f;

            float strafe = 0f;
            if (Input.GetKey(KeyCode.D)) strafe += 1f;
            if (Input.GetKey(KeyCode.A)) strafe -= 1f;

            moveInput = new Vector2(strafe, forward);
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            verticalInput = 0f;
            if (Input.GetKey(KeyCode.E)) verticalInput += 1f;
            if (Input.GetKey(KeyCode.Q)) verticalInput -= 1f;

            yawInput = 0f;
            if (Input.GetKey(KeyCode.RightArrow)) yawInput += 1f;
            if (Input.GetKey(KeyCode.LeftArrow)) yawInput -= 1f;

            if (Input.GetMouseButton(1))
            {
                yawInput += Input.GetAxis("Mouse X") * mouseYawSensitivity;
            }
        }

        private void ApplyRotation()
        {
            if (Mathf.Abs(yawInput) > 0.001f)
            {
                Quaternion deltaYaw = Quaternion.Euler(0f, yawInput * yawSpeed * Time.fixedDeltaTime, 0f);
                rb.MoveRotation(rb.rotation * deltaYaw);
            }
        }

        private void ApplyMovement()
        {
            Vector3 desiredHorizontal = (transform.forward * moveInput.y + transform.right * moveInput.x) * horizontalSpeed;
            Vector3 desiredVertical = Vector3.up * (verticalInput * verticalSpeed);
            Vector3 targetVelocity = desiredHorizontal + desiredVertical;

            currentVelocity = Vector3.Lerp(currentVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
            rb.linearVelocity = currentVelocity;
        }

        private void ClampPosition()
        {
            Vector3 pos = rb.position;
            bool clamped = false;

            if (pos.y < minAltitude)
            {
                pos.y = minAltitude;
                if (rb.linearVelocity.y < 0f)
                {
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                }
                clamped = true;
            }
            else if (pos.y > maxAltitude)
            {
                pos.y = maxAltitude;
                if (rb.linearVelocity.y > 0f)
                {
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                }
                clamped = true;
            }

            float clampedX = Mathf.Clamp(pos.x, -arenaHalfExtent, arenaHalfExtent);
            float clampedZ = Mathf.Clamp(pos.z, -arenaHalfExtent, arenaHalfExtent);
            if (!Mathf.Approximately(clampedX, pos.x) || !Mathf.Approximately(clampedZ, pos.z))
            {
                pos.x = clampedX;
                pos.z = clampedZ;
                clamped = true;
            }

            if (clamped)
            {
                rb.position = pos;
            }
        }

        private void UpdateRotors()
        {
            if (rotors == null)
                return;

            float spinDelta = rotorSpinSpeed * Time.deltaTime;
            for (int i = 0; i < rotors.Length; i++)
            {
                if (rotors[i] != null)
                {
                    rotors[i].Rotate(Vector3.up, spinDelta, Space.Self);
                }
            }
        }

        private void UpdateVisualTilt()
        {
            if (visualModel == null)
                return;

            float targetPitch = moveInput.y * maxTiltAngle;
            float targetRoll = -moveInput.x * maxTiltAngle;
            Quaternion targetLocalRot = Quaternion.Euler(targetPitch, 0f, targetRoll);
            visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, targetLocalRot, tiltSmoothSpeed * Time.deltaTime);
        }

        private void UpdateHoverAudio()
        {
            if (hoverAudioSource == null || !hoverAudioSource.isPlaying)
                return;

            float speedRatio = Mathf.Clamp01(currentVelocity.magnitude / horizontalSpeed);
            hoverAudioSource.pitch = Mathf.Lerp(minPitch, maxPitch, speedRatio);
        }
    }
}

