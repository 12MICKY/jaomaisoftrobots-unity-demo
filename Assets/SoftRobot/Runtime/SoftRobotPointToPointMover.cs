using UnityEngine;

namespace SoftRobotUnity
{
    /// <summary>Moves a soft robot smoothly between two world-space points.</summary>
    [DisallowMultipleComponent]
    public sealed class SoftRobotPointToPointMover : MonoBehaviour
    {
        [Header("World-space path")]
        public Vector3 pointA = new Vector3(0f, 0.006f, 0f);
        public Vector3 pointB = new Vector3(0.25f, 0.006f, 0.1f);

        [Header("Motion")]
        [Min(0.000001f)] public float speedMetresPerSecond = 0.0008f;
        public bool pingPong = true;
        public bool smoothMotion = true;
        public bool faceTravelDirection = true;

        private float distance;
        private float elapsed;
        private bool movingForward = true;
        private Quaternion uprightBaseRotation;

        private void OnEnable()
        {
            distance = Vector3.Distance(pointA, pointB);
            elapsed = 0f;
            movingForward = true;
            uprightBaseRotation = Quaternion.Euler(-90f, 0f, 0f);
            transform.position = pointA;
            FaceDirection(pointB - pointA);
        }

        private void Update()
        {
            distance = Vector3.Distance(pointA, pointB);
            if (distance < 0.000001f)
            {
                transform.position = pointA;
                return;
            }

            elapsed += Time.deltaTime;
            float duration = distance / Mathf.Max(0.000001f, speedMetresPerSecond);
            float linearT = Mathf.Clamp01(elapsed / duration);
            float t = smoothMotion
                ? linearT * linearT * (3f - 2f * linearT)
                : linearT;

            Vector3 from = movingForward ? pointA : pointB;
            Vector3 to = movingForward ? pointB : pointA;
            transform.position = Vector3.Lerp(from, to, t);
            FaceDirection(to - from);

            if (linearT < 1f)
                return;

            if (pingPong)
            {
                movingForward = !movingForward;
                elapsed = 0f;
            }
            else
            {
                enabled = false;
            }
        }

        private void FaceDirection(Vector3 direction)
        {
            if (!faceTravelDirection)
                return;

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.000001f)
                return;

            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * uprightBaseRotation;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.1f, 0.8f, 1f, 1f);
            Gizmos.DrawLine(pointA, pointB);
            Gizmos.DrawSphere(pointA, 0.012f);
            Gizmos.color = new Color(1f, 0.35f, 0.1f, 1f);
            Gizmos.DrawSphere(pointB, 0.012f);
        }
    }
}
