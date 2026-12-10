using UnityEngine;

namespace Castaway.Core
{
    /// <summary>
    /// Moves the raft itself through a fixed world. The ocean disc follows the
    /// raft so the sea is always beneath it, while islands and debris stay
    /// where they were spawned and drift past naturally as the raft advances.
    /// </summary>
    public class WorldMover : MonoBehaviour
    {
        public static WorldMover Instance { get; private set; }

        [SerializeField] private bool moveRaft = true;
        [SerializeField] private Transform raft;
        [SerializeField] private Transform player;
        [SerializeField] private Transform ocean;

        private int holdCount;

        public bool IsHeld
        {
            get { return holdCount > 0; }
        }

        public float TraveledDistance { get; private set; }

        public Vector3 LastDelta { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (!moveRaft || IsHeld || Time.timeScale <= 0f)
            {
                LastDelta = Vector3.zero;
                return;
            }

            Castaway.Raft.RaftController raftController = Castaway.Raft.RaftController.Instance;
            if (raftController == null || raft == null)
            {
                LastDelta = Vector3.zero;
                return;
            }

            Vector3 velocity = raftController.CurrentVelocity;
            Vector3 delta = velocity * Time.deltaTime;
            LastDelta = delta;
            TraveledDistance += velocity.magnitude * Time.deltaTime;

            raft.position += delta;

            if (Castaway.Player.PlayerController.Instance != null
                && Castaway.Player.PlayerController.Instance.IsAboardRaft
                && player != null)
            {
                Castaway.Player.PlayerController.Instance.ApplyWorldDelta(delta);
            }

            if (ocean != null)
            {
                ocean.position = raft.position + new Vector3(0f, -0.55f, 0f);
            }
        }

        // Kept so spawners and save/load code do not need to change: with a
        // truly moving raft there is no need to shift world anchors any more.
        public void Register(Transform anchor)
        {
        }

        public void Unregister(Transform anchor)
        {
        }

        public void PushHold()
        {
            holdCount++;
        }

        public void PopHold()
        {
            holdCount = Mathf.Max(0, holdCount - 1);
        }

        public void ClearHolds()
        {
            holdCount = 0;
        }
    }
}
