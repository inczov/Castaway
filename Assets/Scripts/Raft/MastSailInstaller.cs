using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>Marks the raft as wind-powered when the crafted mast is placed.</summary>
    public class MastSailInstaller : MonoBehaviour
    {
        private void Awake()
        {
            if (RaftController.Instance != null)
            {
                RaftController.Instance.HasSail = true;
            }
        }
    }
}
