using UnityEngine;

namespace Castaway.Core
{
    /// <summary>
    /// Anything the player can focus with the cursor and activate with E.
    /// </summary>
    public interface IInteractable
    {
        string GetInteractionPrompt(GameObject interactor);
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
