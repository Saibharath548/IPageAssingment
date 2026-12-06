using UnityEngine;

namespace DroneCombat
{
    /// <summary>
    /// Smooth third-person follow camera that tracks the player drone.
    /// </summary>
    public class DroneCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 4f, -9f);
        [SerializeField] private float positionSmoothTime = 0.14f;
        [SerializeField] private float rotationSmoothSpeed = 8f;
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 0.5f, 4f);

        private Vector3 positionVelocity;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desiredPosition = target.TransformPoint(localOffset);
            desiredPosition.y = Mathf.Max(desiredPosition.y, 1.2f);

            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref positionVelocity, positionSmoothTime);

            Vector3 lookTarget = target.TransformPoint(lookAtOffset);
            Vector3 lookDirection = lookTarget - transform.position;
            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion desiredRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationSmoothSpeed * Time.deltaTime);
            }
        }
    }
}

