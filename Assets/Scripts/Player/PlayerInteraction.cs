using Castaway.Core;
using Castaway.Raft;
using Castaway.UI;
using Castaway.World;
using UnityEngine;

namespace Castaway.Player
{
    /// <summary>
    /// Cursor raycast interaction: E on the focused IInteractable, plus island
    /// boarding and returning to the raft.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        public static PlayerInteraction Instance { get; private set; }

        [SerializeField] private float interactRange = 3.6f;
        [SerializeField] private IsometricCamera isometricCamera;
        [SerializeField] private RaftGridSystem raftGrid;

        private IInteractable focused;
        private Vector3 focusedPoint;
        private ProceduralIsland nearbyIsland;
        private ProceduralIsland currentIsland;
        private bool canBoardIsland;
        private bool canBoardRaft;

        private void Awake()
        {
            Instance = this;
            if (isometricCamera == null)
            {
                isometricCamera = Object.FindFirstObjectByType<IsometricCamera>();
            }
            if (raftGrid == null)
            {
                raftGrid = Object.FindFirstObjectByType<RaftGridSystem>();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            RaftController raft = RaftController.Instance;
            if (raft != null && raft.AtHelm)
            {
                SetPrompt("[E] Leave the helm");
                if (Input.GetKeyDown(KeyCode.E))
                {
                    raft.LeaveHelm();
                }
                return;
            }

            UpdateFocus();
            UpdateBoarding();

            string prompt = string.Empty;
            if (focused != null)
            {
                prompt = focused.GetInteractionPrompt(gameObject);
            }
            else if (canBoardIsland)
            {
                prompt = "[SPACE / E] Jump to island";
            }
            else if (canBoardRaft)
            {
                prompt = "[SPACE / E] Return to raft";
            }
            SetPrompt(prompt);

            // No need to hunt for E: a jump (or a step into the island)
            // boards automatically whenever we are close enough.
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (canBoardIsland)
                {
                    BoardIsland();
                    return;
                }
                if (canBoardRaft)
                {
                    BoardRaft();
                    return;
                }
            }

            if (!Input.GetKeyDown(KeyCode.E))
            {
                return;
            }

            if (focused != null && focused.CanInteract(gameObject))
            {
                focused.Interact(gameObject);
            }
            else if (canBoardIsland)
            {
                BoardIsland();
            }
            else if (canBoardRaft)
            {
                BoardRaft();
            }
        }

        private void UpdateFocus()
        {
            focused = null;
            if (isometricCamera == null)
            {
                return;
            }

            Ray ray = isometricCamera.ScreenRay(Input.mousePosition);
            RaycastHit hit;
            if (!RaycastUtility.TryGetClosestHit(ray, 100f, gameObject, out hit))
            {
                return;
            }
            if ((hit.point - transform.position).sqrMagnitude > interactRange * interactRange)
            {
                return;
            }

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract(gameObject))
            {
                focused = interactable;
                focusedPoint = hit.point;
            }
        }

        private void UpdateBoarding()
        {
            canBoardIsland = false;
            canBoardRaft = false;
            PlayerController controller = PlayerController.Instance;
            if (controller == null)
            {
                return;
            }

            if (controller.IsAboardRaft)
            {
                if (IslandSpawner.Instance != null)
                {
                    nearbyIsland = IslandSpawner.Instance.FindNearestIsland(raftGrid != null ? raftGrid.transform.position : Vector3.zero, 14f);
                    canBoardIsland = nearbyIsland != null && focused == null;
                }
            }
            else if (raftGrid != null)
            {
                Vector3 closest = raftGrid.GetClosestRaftPoint(transform.position);
                Vector3 delta = closest - transform.position;
                delta.y = 0f;
                canBoardRaft = delta.sqrMagnitude <= 100f;
            }
        }

        public void BoardIslandFromCollider(ProceduralIsland island)
        {
            if (island == null || !IsAboardPlayer())
            {
                return;
            }
            nearbyIsland = island;
            BoardIsland();
        }

        private bool IsAboardPlayer()
        {
            PlayerController controller = PlayerController.Instance;
            return controller != null && !controller.IsAboardRaft;
        }

        public void BoardIsland()
        {
            if (nearbyIsland == null || PlayerController.Instance == null)
            {
                return;
            }
            Vector3 point = nearbyIsland.GetBoardingPoint(transform.position);
            PlayerController.Instance.Teleport(point);
            PlayerController.Instance.SetAboardRaft(false);
            nearbyIsland.SetExplored(true);
            currentIsland = nearbyIsland;
            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.PushHold();
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowNotification("Island explored. The raft waits for you.");
            }
        }

        private void BoardRaft()
        {
            if (raftGrid == null || PlayerController.Instance == null)
            {
                return;
            }
            PlayerController.Instance.Teleport(raftGrid.GetClosestRaftPoint(transform.position));
            PlayerController.Instance.SetAboardRaft(true);
            if (currentIsland != null)
            {
                currentIsland.SetExplored(false);
                currentIsland = null;
            }
            if (WorldMover.Instance != null)
            {
                WorldMover.Instance.PopHold();
            }
        }

        private void SetPrompt(string prompt)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetPrompt(prompt);
            }
        }
    }
}
