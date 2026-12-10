using Castaway.Core;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Lets the player take or leave the helm by interacting with the helm prop.
    /// </summary>
    public class HelmInteractable : MonoBehaviour, IInteractable
    {
        public string GetInteractionPrompt(GameObject interactor)
        {
            bool atHelm = RaftController.Instance != null && RaftController.Instance.AtHelm;
            return atHelm
                ? "[E] Leave the helm"
                : "[E] Take the helm  (WASD steers, W/S sets speed)";
        }

        public bool CanInteract(GameObject interactor)
        {
            return RaftController.Instance != null;
        }

        public void Interact(GameObject interactor)
        {
            RaftController raft = RaftController.Instance;
            if (raft == null)
            {
                return;
            }
            if (raft.AtHelm)
            {
                raft.LeaveHelm();
            }
            else
            {
                raft.EnterHelm();
            }
        }
    }
}
