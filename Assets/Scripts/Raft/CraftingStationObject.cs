using Castaway.Core;
using Castaway.Crafting;
using Castaway.UI;
using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>
    /// Workbench interaction: opens the advanced crafting station.
    /// </summary>
    public class CraftingStationObject : MonoBehaviour, IInteractable
    {
        [SerializeField] private CraftingStation station = CraftingStation.Workbench;

        public CraftingStation Station
        {
            get { return station; }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            return station == CraftingStation.Workbench ? "[E] Use workbench" : "[E] Cook";
        }

        public bool CanInteract(GameObject interactor)
        {
            return true;
        }

        public void Interact(GameObject interactor)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenCrafting(station);
            }
        }
    }
}
