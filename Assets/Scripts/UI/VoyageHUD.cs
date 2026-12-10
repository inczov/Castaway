using Castaway.Core;
using Castaway.Raft;
using UnityEngine;
using UnityEngine.UI;

namespace Castaway.UI
{
    /// <summary>Small always-on readout for voyage distance and raft speed.</summary>
    public class VoyageHUD : MonoBehaviour
    {
        [SerializeField] private Text readout;

        private void Update()
        {
            if (readout == null)
            {
                return;
            }
            WorldMover mover = WorldMover.Instance;
            RaftController raft = RaftController.Instance;
            readout.text = string.Format("VOYAGE {0:0} m   •   {1:0.0} m/s",
                mover != null ? mover.TraveledDistance : 0f,
                raft != null ? raft.CurrentSpeed : 0f);
        }
    }
}
