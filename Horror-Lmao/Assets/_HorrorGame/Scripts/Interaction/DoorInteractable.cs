using UnityEngine;

namespace HorrorGame
{
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        [Header("Door Settings")]
        [SerializeField] private string doorName = "Pintu";
        [SerializeField] private Transform doorPivot;
        [SerializeField] private float openAngle = 92f;
        [SerializeField] private float openSpeed = 4.8f;
        [SerializeField] private bool isExitDoor;
        [SerializeField] private bool isCellDoor;
        [SerializeField] private float lockpickDuration = 2.6f;
        [SerializeField] private GameObject padlockVisual;
        [SerializeField] private HorrorAudioManager audioManager;

        private Quaternion closedRotation;
        private Quaternion openRotation;
        private bool isOpen;
        private bool cellUnlocked;
        private bool exitUnlocked;
        private float lockpickProgress;
        private float lockpickSoundTimer;
        private bool isBeingPickedThisFrame;
        private GhostAI cachedGhost;

        public bool IsOpen => isOpen;
        public bool IsExitDoor => isExitDoor;
        public bool IsCellDoor => isCellDoor;
        public bool IsLocked => (isExitDoor && !exitUnlocked && (HorrorGameManager.Instance == null || !HorrorGameManager.Instance.HasAllKeys)) ||
                                (isCellDoor && !cellUnlocked);

        public bool RequiresHold => isCellDoor && !cellUnlocked &&
                                    HorrorGameManager.Instance != null &&
                                    HorrorGameManager.Instance.HasCellKey;

        private void Awake()
        {
            if (doorPivot == null)
            {
                doorPivot = transform;
            }
            closedRotation = doorPivot.localRotation;
            openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        }

        private void Start()
        {
            cachedGhost = FindFirstObjectByType<GhostAI>();
        }

        private void Update()
        {
            if (doorPivot != null)
            {
                Quaternion target = isOpen ? openRotation : closedRotation;
                doorPivot.localRotation = Quaternion.Slerp(doorPivot.localRotation, target, Time.deltaTime * openSpeed);
            }

            if (!isBeingPickedThisFrame && lockpickProgress > 0f && !cellUnlocked)
            {
                lockpickProgress = Mathf.MoveTowards(lockpickProgress, 0f, Time.deltaTime * 0.22f);
            }
            isBeingPickedThisFrame = false;
        }

        public string GetPrompt()
        {
            var gm = HorrorGameManager.Instance;
            if (isExitDoor)
            {
                if (exitUnlocked)
                {
                    return isOpen ? $"[E] Tutup {doorName}" : $"[E] Buka {doorName}";
                }
                if (gm != null && !gm.HasAllKeys)
                {
                    return $"[E] {doorName} Terkunci ({gm.KeysCollected}/{gm.TotalKeysRequired} Kunci)";
                }
                return $"[E] Buka Gembok {doorName}";
            }

            if (isCellDoor && !cellUnlocked)
            {
                if (gm != null && gm.HasCellKey)
                {
                    if (lockpickProgress > 0.01f)
                    {
                        int pct = Mathf.Clamp(Mathf.RoundToInt(lockpickProgress * 100f), 1, 99);
                        return $"[Tahan E] Membobol Gembok Sel... {pct}%";
                    }
                    return $"[Tahan E] Bobol Gembok {doorName} (Pakai Kawat)";
                }
                return $"[E] {doorName} Digembok (Cari Kawat di Dalam Sel)";
            }

            return isOpen ? $"[E] Tutup {doorName}" : $"[E] Buka {doorName}";
        }

        public void TickHoldInteract(PlayerInteractor interactor, float dt)
        {
            if (!RequiresHold) return;

            isBeingPickedThisFrame = true;
            lockpickProgress += dt / Mathf.Max(0.5f, lockpickDuration);

            lockpickSoundTimer -= dt;
            if (lockpickSoundTimer <= 0f)
            {
                lockpickSoundTimer = 0.55f;
                if (audioManager != null) audioManager.PlayDoorLocked();
            }

            if (lockpickProgress >= 1f)
            {
                lockpickProgress = 1f;
                cellUnlocked = true;
                isOpen = true;
                if (padlockVisual != null) padlockVisual.SetActive(false);
                if (audioManager != null) audioManager.PlayDoorToggle(true);

                // Metallic snap alerts Sackhead if he is near the south wing!
                AlertGhostSound(14.0f);

                if (HorrorGameManager.Instance != null)
                {
                    HorrorGameManager.Instance.OnCellEscaped();
                }
            }
        }

        public void Interact(PlayerInteractor interactor)
        {
            var gm = HorrorGameManager.Instance;

            if (isExitDoor)
            {
                if (!exitUnlocked)
                {
                    if (gm != null && !gm.HasAllKeys)
                    {
                        if (audioManager != null) audioManager.PlayDoorLocked();
                        AlertGhostSound(12f);
                        return;
                    }

                    exitUnlocked = true;
                    isOpen = true;
                    if (padlockVisual != null) padlockVisual.SetActive(false);
                    if (audioManager != null) audioManager.PlayDoorToggle(true);
                    if (gm != null) gm.OnExitDoorUnlocked(transform.position);
                    return;
                }

                ToggleDoor(alertGhost: true);
                return;
            }

            if (isCellDoor && !cellUnlocked)
            {
                if (gm == null || !gm.HasCellKey)
                {
                    if (audioManager != null) audioManager.PlayDoorLocked();
                    return;
                }
                // Hold E is handled by TickHoldInteract
                return;
            }

            ToggleDoor(alertGhost: true);
        }

        public void ToggleDoor(bool alertGhost = true)
        {
            isOpen = !isOpen;
            if (audioManager != null) audioManager.PlayDoorToggle(isOpen);
            if (alertGhost)
            {
                // Slamming/opening wooden house doors creates audible noise nearby!
                AlertGhostSound(12.0f);
            }
        }

        public void OpenForGhost()
        {
            if (isExitDoor || (isCellDoor && !cellUnlocked) || isOpen) return;
            isOpen = true;
            if (audioManager != null) audioManager.PlayDoorToggle(true);
        }

        private void AlertGhostSound(float radius)
        {
            if (cachedGhost == null) cachedGhost = FindFirstObjectByType<GhostAI>();
            if (cachedGhost != null)
            {
                cachedGhost.HearNoise(transform.position, radius);
            }
        }
    }
}
