using UnityEngine;

namespace HorrorGame
{
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        [Header("Hiding Spot Settings")]
        [SerializeField] private string spotName = "Lemari";
        [SerializeField] private Transform hideCameraPoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private float peekYawLimit = 45f;
        [SerializeField] private bool playDoorSfx = true;
        [SerializeField] private HorrorAudioManager audioManager;

        private bool playerInside;
        private FirstPersonController cachedPlayer;
        private FlashlightController cachedFlashlight;
        private GhostAI cachedGhost;
        private Vector3 savedPlayerPos;
        private Quaternion savedPlayerRot;

        public bool IsPlayerInside => playerInside;
        public string SpotName => spotName;

        private void Start()
        {
            cachedGhost = FindFirstObjectByType<GhostAI>();
            if (audioManager == null) audioManager = FindFirstObjectByType<HorrorAudioManager>();
        }

        private void Update()
        {
            if (!playerInside) return;
            if (HorrorGameManager.Instance != null && HorrorGameManager.Instance.CurrentState != GameState.Playing)
            {
                ForceExitHide();
            }
        }

        public string GetPrompt()
        {
            return playerInside
                ? $"[E] Keluar dari {spotName}"
                : $"[E] Sembunyi di {spotName}";
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (playerInside)
            {
                ExitHide();
            }
            else
            {
                EnterHide(interactor);
            }
        }

        private void EnterHide(PlayerInteractor interactor)
        {
            if (interactor == null) return;
            cachedPlayer = interactor.GetComponent<FirstPersonController>();
            cachedFlashlight = interactor.GetComponent<FlashlightController>();
            if (cachedPlayer == null) return;

            // Check if Sackhead saw the player climb in (up to 8.5m) OR remembers player reusing same hiding spot in chase!
            bool spottedEntering = false;
            if (cachedGhost == null) cachedGhost = FindFirstObjectByType<GhostAI>();
            if (cachedGhost != null)
            {
                if (cachedGhost.CanDirectlySeePlayer(8.5f) || cachedGhost.DidPlayerRepeatHidingSpot(this))
                {
                    spottedEntering = true;
                }
                cachedGhost.RecordHidingSpotUsed(this);
            }

            savedPlayerPos = cachedPlayer.transform.position;
            savedPlayerRot = cachedPlayer.transform.rotation;

            playerInside = true;
            if (playDoorSfx && audioManager != null)
            {
                audioManager.PlayDoorToggle(true);
            }
            Transform target = hideCameraPoint != null ? hideCameraPoint : transform;
            cachedPlayer.EnterHiding(target, peekYawLimit, this);

            // Auto turn off flashlight when hiding so player stays stealthy
            if (cachedFlashlight != null && cachedFlashlight.IsOn)
            {
                cachedFlashlight.SetFlashlight(false, playSound: true);
            }

            if (HorrorGameManager.Instance != null)
            {
                HorrorGameManager.Instance.SetPlayerHiding(true, spotName, spottedEntering);
            }

            if (spottedEntering && cachedGhost != null)
            {
                cachedGhost.AlertSpottedHidingSpot(this);
            }
        }

        public void ExitHide()
        {
            if (!playerInside) return;
            playerInside = false;

            if (playDoorSfx && audioManager != null)
            {
                audioManager.PlayDoorToggle(false);
            }

            if (cachedPlayer != null)
            {
                Vector3 outPos = exitPoint != null ? exitPoint.position : savedPlayerPos;
                Quaternion outRot = exitPoint != null ? exitPoint.rotation : savedPlayerRot;
                cachedPlayer.ExitHiding(outPos, outRot);
            }

            if (HorrorGameManager.Instance != null)
            {
                HorrorGameManager.Instance.SetPlayerHiding(false, string.Empty, false);
            }
        }

        public void ForceExitHide()
        {
            if (!playerInside) return;
            playerInside = false;

            if (playDoorSfx && audioManager != null)
            {
                audioManager.PlayDoorToggle(false);
            }

            if (cachedPlayer != null)
            {
                Vector3 outPos = exitPoint != null ? exitPoint.position : savedPlayerPos;
                Quaternion outRot = exitPoint != null ? exitPoint.rotation : savedPlayerRot;
                cachedPlayer.ExitHiding(outPos, outRot);
            }
        }
    }
}
