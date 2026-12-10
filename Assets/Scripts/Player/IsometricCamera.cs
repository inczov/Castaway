using Castaway.World;
using UnityEngine;

namespace Castaway.Player
{
    /// <summary>
    /// First-person camera. Keeps the old IsometricCamera API (ScreenRay,
    /// TryGetGroundPoint, ForwardOnPlane, RightOnPlane) so interaction,
    /// building and combat code keep working, but the view is now eye-level
    /// with mouse look and a small ocean bob while aboard the raft.
    /// </summary>
    public class IsometricCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float yaw = 42f;
        [SerializeField] private float pitch = -2f;
        [SerializeField] private float lookSensitivity = 0.13f;
        [SerializeField] private float focusHeight = 1.62f;
        [SerializeField] private float oceanBob = 0.08f;
        [SerializeField] private float sway = 0.03f;

        private Camera cameraComponent;

        public Transform Target
        {
            get { return target; }
        }

        public bool IsFirstPerson
        {
            get { return true; }
        }

        public float Yaw
        {
            get { return yaw; }
        }

        public float Pitch
        {
            get { return pitch; }
        }

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
        }

        private void Start()
        {
            if (target == null && PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }
            // In first person the body would fill the lower half of the view.
            // Hide the local character model but keep its ground shadow.
            if (target != null)
            {
                Renderer[] bodyRenderers = target.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    if (bodyRenderers[i].name.IndexOf("Shadow", System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        bodyRenderers[i].enabled = false;
                    }
                }
            }
            SnapToTarget();
        }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0f)
            {
                return;
            }
            yaw += Input.GetAxisRaw("Mouse X") * lookSensitivity * 10f;
            pitch -= Input.GetAxisRaw("Mouse Y") * lookSensitivity * 10f;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 eye = target.position + Vector3.up * focusHeight;
            if (PlayerController.Instance != null && PlayerController.Instance.IsAboardRaft && WaterSurface.Instance != null)
            {
                float time = Time.time;
                float wave = WaterSurface.EvaluateWaveOffset(target.position, time).y;
                eye.y += wave * oceanBob;
                eye.x += Mathf.Sin(time * 0.43f) * sway * 0.25f;
                eye.z += Mathf.Cos(time * 0.37f) * sway * 0.25f;
            }

            transform.position = eye;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        public Vector3 ForwardOnPlane
        {
            get { return Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; }
        }

        public Vector3 RightOnPlane
        {
            get { return Quaternion.Euler(0f, yaw, 0f) * Vector3.right; }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }
            transform.position = target.position + Vector3.up * focusHeight;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        public void AddYaw(float delta)
        {
            yaw += delta;
        }

        public void ResetLook(float newYaw = 42f, float newPitch = -2f)
        {
            yaw = newYaw;
            pitch = newPitch;
            SnapToTarget();
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public Ray ScreenRay(Vector3 screenPosition)
        {
            if (cameraComponent == null)
            {
                cameraComponent = GetComponent<Camera>();
            }
            Vector3 point = Cursor.lockState == CursorLockMode.Locked
                ? new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f)
                : screenPosition;
            return cameraComponent.ScreenPointToRay(point);
        }

        public bool TryGetGroundPoint(Vector3 screenPosition, float planeHeight, out Vector3 point)
        {
            point = Vector3.zero;
            Plane plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
            Ray ray = ScreenRay(screenPosition);
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }
            return false;
        }
    }
}
