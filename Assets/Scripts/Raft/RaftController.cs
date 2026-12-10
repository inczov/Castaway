using Castaway.Core;
using Castaway.Player;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Auto-drifting raft. The raft itself sails through a fixed world
    /// (WorldMover advances its position and the ocean disc follows it).
    /// The player can take the helm to steer laterally and change speed.
    /// </summary>
    public class RaftController : MonoBehaviour
    {
        public static RaftController Instance { get; private set; }

        [Header("Drift")]
        [SerializeField] private float baseSpeed = 1.5f;
        [SerializeField] private float currentSpeed = 1.5f;
        [SerializeField] private float minSpeed = 0.4f;
        [SerializeField] private float maxSpeed = 4f;
        [SerializeField] private float turnSpeed = 42f;
        [SerializeField] private float steering = 0f;
        [SerializeField] private float steerReturnSpeed = 1.6f;
        [SerializeField] private bool hasSail = false;
        [SerializeField] private float rowTargetSpeed = 2.1f;
        [SerializeField] private float rowAcceleration = 1.4f;

        [Header("Helm")]
        [SerializeField] private Transform helmSeat;
        [SerializeField] private Transform helmWheel;
        [SerializeField] private Transform sail;

        public bool AtHelm { get; private set; }

        public Vector3 CurrentVelocity
        {
            get { return transform.forward * currentSpeed; }
        }

        public float CurrentSpeed
        {
            get { return currentSpeed; }
        }

        public float Steering
        {
            get { return steering; }
        }

        public bool HasSail
        {
            get { return hasSail; }
            set { hasSail = value; }
        }

        public bool IsRowing { get; private set; }

        public float TurnSpeed
        {
            get { return turnSpeed; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            currentSpeed = baseSpeed;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            bool aboard = PlayerController.Instance != null && PlayerController.Instance.IsAboardRaft;
            IsRowing = false;

            if (!hasSail)
            {
                // No sail yet: the only way forward is to row. Hold SPACE.
                IsRowing = aboard && Input.GetKey(KeyCode.Space);
                float target = IsRowing ? rowTargetSpeed : minSpeed;
                currentSpeed = Mathf.MoveTowards(currentSpeed, target, rowAcceleration * Time.deltaTime);
            }
            else if (AtHelm)
            {
                float vertical = Input.GetAxisRaw("Vertical");
                currentSpeed = Mathf.Clamp(currentSpeed + vertical * 1.6f * Time.deltaTime, minSpeed, maxSpeed);
            }

            if (AtHelm)
            {
                float horizontal = Input.GetAxisRaw("Horizontal");
                steering = Mathf.MoveTowards(steering, horizontal, steerReturnSpeed * Time.deltaTime);
            }
            else
            {
                steering = Mathf.MoveTowards(steering, 0f, steerReturnSpeed * 0.5f * Time.deltaTime);
            }

            if (helmWheel != null)
            {
                helmWheel.Rotate(0f, 0f, -steering * 120f * Time.deltaTime, Space.Self);
            }
            if (sail != null)
            {
                Vector3 scale = sail.localScale;
                scale.x = Mathf.Lerp(scale.x, 0.8f + currentSpeed * 0.12f, Time.deltaTime * 2f);
                sail.localScale = scale;
            }
        }

        public void EnterHelm()
        {
            AtHelm = true;
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                player.ControlEnabled = false;
                if (helmSeat != null)
                {
                    player.Teleport(helmSeat.position + Vector3.up * 0.1f);
                }
            }
        }

        public void LeaveHelm()
        {
            if (!AtHelm)
            {
                return;
            }
            AtHelm = false;
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                player.ControlEnabled = true;
            }
        }
    }
}
