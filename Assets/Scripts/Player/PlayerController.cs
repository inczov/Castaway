using Castaway.Core;
using Castaway.World;
using UnityEngine;

namespace Castaway.Player
{
    /// <summary>
    /// WASD movement relative to the isometric camera, mouse-facing rotation,
    /// gravity, sprinting and raft/island state tracking.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.8f;
        [SerializeField] private float rotationSpeed = 14f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float sprintStaminaPerSecond = 14f;

        [Header("References")]
        [SerializeField] private IsometricCamera isometricCamera;

        private CharacterController controller;
        private float verticalVelocity;
        private bool controlEnabled = true;

        public bool IsAboardRaft { get; private set; } = true;
        public bool IsSwimming { get; private set; }
        public bool ControlEnabled
        {
            get { return controlEnabled; }
            set { controlEnabled = value; }
        }

        public IsometricCamera Camera
        {
            get { return isometricCamera; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            controller = GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.skinWidth = 0.04f;
                controller.stepOffset = 0.35f;
                controller.slopeLimit = 50f;
                controller.minMoveDistance = 0f;
            }
            if (isometricCamera == null)
            {
                isometricCamera = Object.FindFirstObjectByType<IsometricCamera>();
            }
        }

        private void Update()
        {
            if (!controlEnabled || Time.timeScale <= 0f)
            {
                return;
            }

            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            Vector3 forward = isometricCamera != null ? isometricCamera.ForwardOnPlane : Vector3.forward;
            Vector3 right = isometricCamera != null ? isometricCamera.RightOnPlane : Vector3.right;
            Vector3 moveDirection = (forward * input.z + right * input.x);

            bool wantsSprint = Input.GetKey(KeyCode.LeftShift) && moveDirection.sqrMagnitude > 0.01f;
            float speed = walkSpeed;
            PlayerStats stats = PlayerStats.Instance;
            if (wantsSprint && stats != null && stats.ConsumeStamina(sprintStaminaPerSecond * Time.deltaTime))
            {
                speed = sprintSpeed;
            }

            WaterSurface water = WaterSurface.Instance;
            float waterY = water != null ? water.SampleHeight(transform.position) : -0.55f;
            IsSwimming = !IsAboardRaft && water != null && transform.position.y < waterY + 0.55f;

            Vector3 motion;
            if (IsSwimming)
            {
                // Buoyant swimming: keep the head above the swell instead of
                // sinking and getting teleported back to the raft.
                verticalVelocity = 0f;
                float targetY = waterY - 0.35f;
                float rise = Mathf.Clamp((targetY - transform.position.y) * 5f, -3f, 3f);
                motion = moveDirection * (speed * 0.55f) + Vector3.up * rise;
            }
            else
            {
                if (controller.isGrounded && verticalVelocity < 0f)
                {
                    verticalVelocity = -2f;
                }
                verticalVelocity += gravity * Time.deltaTime;
                motion = moveDirection * speed + Vector3.up * verticalVelocity;
            }
            controller.Move(motion * Time.deltaTime);

            UpdateFacing();
            CheckFallBounds();
        }

        private void UpdateFacing()
        {
            if (isometricCamera == null)
            {
                return;
            }
            if (isometricCamera.IsFirstPerson)
            {
                Quaternion target = Quaternion.Euler(0f, isometricCamera.Yaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
                return;
            }
            Vector3 point;
            if (isometricCamera.TryGetGroundPoint(Input.mousePosition, transform.position.y, out point))
            {
                Vector3 direction = point - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.05f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
                }
            }
        }

        private void CheckFallBounds()
        {
            if (transform.position.y < -12f)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ReturnPlayerToRaft(12f);
                }
                else
                {
                    Teleport(new Vector3(0f, 1.2f, 0f));
                }
                verticalVelocity = 0f;
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (IsAboardRaft || PlayerInteraction.Instance == null)
            {
                return;
            }
            Castaway.World.ProceduralIsland island = hit.collider.GetComponentInParent<Castaway.World.ProceduralIsland>();
            if (island != null)
            {
                PlayerInteraction.Instance.BoardIslandFromCollider(island);
            }
        }

        /// <summary>Applied by WorldMover while the player is aboard the raft.</summary>
        public void ApplyWorldDelta(Vector3 delta)
        {
            if (controller != null)
            {
                controller.Move(delta);
            }
            else
            {
                transform.position += delta;
            }
        }

        public void Teleport(Vector3 position)
        {
            if (controller == null)
            {
                transform.position = position;
                return;
            }
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }

        public void SetAboardRaft(bool aboard)
        {
            IsAboardRaft = aboard;
        }
    }
}
