using UnityEngine;

namespace MySecondTry.Core
{
    public interface IInteractable
    {
        bool CanInteract { get; }
        Transform InteractTransform { get; }
        void OnInteract(GameObject interactor);
        void SetInteractFocused(bool isFocused);
    }
}
