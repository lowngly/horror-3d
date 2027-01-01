using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Raycast Settings")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float interactDistance = 3.1f;
        [SerializeField] private LayerMask interactLayerMask = ~0;
        [SerializeField] private HorrorHUD hud;

        private IInteractable currentTarget;
        private FirstPersonController playerFps;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
            playerFps = GetComponent<FirstPersonController>();
        }

        private void Update()
        {
            if (HorrorGameManager.Instance != null && HorrorGameManager.Instance.CurrentState != GameState.Playing)
            {
                ClearPrompt();
                return;
            }

            if (playerFps != null && playerFps.IsHidden && playerFps.CurrentHidingSpot != null)
            {
                currentTarget = null;
                if (hud != null)
                {
                    hud.SetInteractPrompt(playerFps.CurrentHidingSpot.GetPrompt(), true);
                }

                var kbHidden = Keyboard.current;
                if (kbHidden != null && kbHidden.eKey.wasPressedThisFrame)
                {
                    playerFps.CurrentHidingSpot.ExitHide();
                }
                return;
            }

            ScanForInteractable();

            var kb = Keyboard.current;
            if (currentTarget != null && kb != null)
            {
                if (currentTarget is DoorInteractable door && door.RequiresHold)
                {
                    if (kb.eKey.isPressed)
                    {
                        door.TickHoldInteract(this, Time.deltaTime);
                        if (hud != null)
                        {
                            hud.SetInteractPrompt(door.GetPrompt(), true);
                        }
                    }
                }
                else if (kb.eKey.wasPressedThisFrame)
                {
                    currentTarget.Interact(this);
                }
            }
        }

        private void ScanForInteractable()
        {
            currentTarget = null;
            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactLayerMask, QueryTriggerInteraction.Collide))
            {
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    currentTarget = interactable;
                    if (hud != null)
                    {
                        hud.SetInteractPrompt(interactable.GetPrompt(), true);
                    }
                    return;
                }
            }

            ClearPrompt();
        }

        private void ClearPrompt()
        {
            currentTarget = null;
            if (hud != null)
            {
                hud.SetInteractPrompt(string.Empty, false);
            }
        }
    }
}
