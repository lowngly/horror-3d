using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HorrorGame
{
    public enum GameState
    {
        MainMenu,
        IntroControls,
        Playing,
        Jumpscare,
        GameOver,
        Victory
    }

    public class HorrorGameManager : MonoBehaviour
    {
        public static HorrorGameManager Instance { get; private set; }

        [Header("Objective Settings")]
        [SerializeField] private int totalKeysRequired = 5;

        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private FlashlightController flashlightController;
        [SerializeField] private PS1RetroDisplay ps1Display;
        [SerializeField] private GhostAI ghostAI;
        [SerializeField] private HorrorHUD hud;
        [SerializeField] private HorrorAudioManager audioManager;
        [SerializeField] private Transform menuCameraAnchor;

        private Transform playerCamTransform;
        private Transform playerCamOriginalParent;
        private Vector3 playerCamOriginalLocalPos;
        private Quaternion playerCamOriginalLocalRot;
        private int stateChangedFrame;
        private bool hasShownHideTutorial;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public int KeysCollected { get; private set; }
        public int TotalKeysRequired => totalKeysRequired;
        public bool HasAllKeys => KeysCollected >= totalKeysRequired;
        public bool HasCellKey { get; private set; }
        public bool HasEscapedCell { get; private set; }
        public bool HasUnlockedExitDoor { get; private set; }
        public float ElapsedTime { get; private set; }

        public event Action<int, int> OnKeyCountChanged;
        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            CurrentState = GameState.MainMenu;
            stateChangedFrame = Time.frameCount;
            KeysCollected = 0;
            HasCellKey = false;
            HasEscapedCell = false;
            HasUnlockedExitDoor = false;
            hasShownHideTutorial = false;
            ElapsedTime = 0f;

            if (playerController != null)
            {
                playerController.SetControlEnabled(false);
                playerCamTransform = playerController.CameraTransform;
                if (playerCamTransform != null)
                {
                    playerCamOriginalParent = playerCamTransform.parent;
                    playerCamOriginalLocalPos = playerCamTransform.localPosition;
                    playerCamOriginalLocalRot = playerCamTransform.localRotation;
                }
            }

            // Show eerie live haunted corridor camera behind the Main Menu!
            if (menuCameraAnchor != null && playerCamTransform != null)
            {
                if (flashlightController != null) flashlightController.SetFlashlight(false, playSound: false);
                playerCamTransform.SetParent(null, true);
                playerCamTransform.position = menuCameraAnchor.position;
                playerCamTransform.rotation = menuCameraAnchor.rotation;
            }

            LockCursor(false);
            OnKeyCountChanged?.Invoke(KeysCollected, totalKeysRequired);
            OnGameStateChanged?.Invoke(CurrentState);

            if (hud != null)
            {
                hud.UpdateKeyCount(KeysCollected, totalKeysRequired);
                hud.SetScreenState(GameState.MainMenu);
            }
        }

        public void OnMainMenuPlayClicked()
        {
            if (CurrentState != GameState.MainMenu) return;
            CurrentState = GameState.IntroControls;
            stateChangedFrame = Time.frameCount;
            OnGameStateChanged?.Invoke(CurrentState);

            if (audioManager != null) audioManager.PlayUIClick();
            if (hud != null) hud.SetScreenState(GameState.IntroControls);
        }

        public void BeginGameplayFromIntro()
        {
            if (CurrentState != GameState.IntroControls) return;
            CurrentState = GameState.Playing;
            stateChangedFrame = Time.frameCount;
            OnGameStateChanged?.Invoke(CurrentState);

            // Restore camera cleanly back to Player's eyes inside the locked Prison Cell!
            if (playerCamTransform != null && playerCamOriginalParent != null)
            {
                playerCamTransform.SetParent(playerCamOriginalParent, false);
                playerCamTransform.localPosition = playerCamOriginalLocalPos;
                playerCamTransform.localRotation = playerCamOriginalLocalRot;
            }
            if (flashlightController != null && flashlightController.HasFlashlight)
            {
                flashlightController.SetFlashlight(true, playSound: false);
            }

            if (hud != null)
            {
                hud.SetScreenState(GameState.Playing);
                hud.ShowMessage("Kamu dikurung di dalam sel... cari sesuatu untuk membobol gembok.", 5.5f);
            }
            if (audioManager != null) audioManager.PlayUIClick();
            if (playerController != null) playerController.SetControlEnabled(true);
            LockCursor(true);
        }

        private void Update()
        {
            if (CurrentState == GameState.MainMenu)
            {
                // Gentle eerie slow sway on the live haunted corridor Menu Camera
                if (menuCameraAnchor != null && playerCamTransform != null)
                {
                    float swayX = Mathf.Sin(Time.unscaledTime * 0.45f) * 0.14f;
                    float swayY = Mathf.Cos(Time.unscaledTime * 0.32f) * 0.05f;
                    playerCamTransform.position = menuCameraAnchor.position + new Vector3(swayX, swayY, 0f);
                    playerCamTransform.rotation = menuCameraAnchor.rotation * Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 0.30f) * 1.6f, 0f);
                }

                if (Time.frameCount > stateChangedFrame)
                {
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    {
                        OnMainMenuPlayClicked();
                    }
                }
                return;
            }

            if (CurrentState == GameState.IntroControls)
            {
                if (Time.frameCount > stateChangedFrame)
                {
                    var kb = UnityEngine.InputSystem.Keyboard.current;
                    var mouse = UnityEngine.InputSystem.Mouse.current;
                    bool startPressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) ||
                                        (mouse != null && mouse.leftButton.wasPressedThisFrame);
                    if (startPressed)
                    {
                        BeginGameplayFromIntro();
                    }
                }
                return;
            }

            if (CurrentState == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;
                UpdateDangerEffects();
            }
            else if (CurrentState == GameState.GameOver || CurrentState == GameState.Victory)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.rKey.wasPressedThisFrame)
                {
                    RestartGame();
                }
            }
        }

        private void UpdateDangerEffects()
        {
            if (ghostAI == null || playerController == null) return;

            float dist = Vector3.Distance(playerController.transform.position, ghostAI.transform.position);
            float danger = Mathf.Clamp01(1f - ((dist - 2.5f) / 14f));
            bool isChasing = ghostAI.CurrentState == GhostAI.GhostState.Chase;
            float terror = isChasing ? Mathf.Max(danger, 0.55f) : danger * 0.55f;

            if (hud != null)
            {
                hud.SetDangerLevel(danger);
            }

            if (flashlightController != null)
            {
                flashlightController.SetInterferenceLevel(danger);
            }

            if (ps1Display != null)
            {
                ps1Display.SetTerrorIntensity(terror);
            }

            if (audioManager != null)
            {
                audioManager.SetHeartbeatIntensity(danger);
            }
        }

        public void CollectCellKey(string keyLabel)
        {
            if (CurrentState != GameState.Playing) return;
            HasCellKey = true;

            if (audioManager != null) audioManager.PlayKeyPickup();
            if (hud != null)
            {
                hud.ShowMessage($"Mengambil {keyLabel}. Tahan [E] di gembok pintu sel.", 4.5f);
            }
        }

        public void OnCellEscaped()
        {
            if (HasEscapedCell) return;
            HasEscapedCell = true;
            if (hud != null)
            {
                hud.ShowMessage("Gembok jebol... cari 5 kunci untuk kabur.", 5f);
            }
        }

        public void CollectKey(string keyLabel)
        {
            if (CurrentState != GameState.Playing) return;

            KeysCollected = Mathf.Clamp(KeysCollected + 1, 0, totalKeysRequired);
            OnKeyCountChanged?.Invoke(KeysCollected, totalKeysRequired);

            if (audioManager != null)
            {
                audioManager.PlayKeyPickup();
            }

            if (hud != null)
            {
                hud.UpdateKeyCount(KeysCollected, totalKeysRequired);
                if (HasAllKeys)
                {
                    hud.ShowMessage("Semua kunci terkumpul! Segera lari ke Pintu Keluar!", 5.5f);
                }
                else
                {
                    hud.ShowMessage($"Menemukan {keyLabel} ({KeysCollected}/{totalKeysRequired}). Hati-hati, dia makin cepat!", 3.5f);
                }
            }

            // Collecting keys makes a subtle metallic clink if Sackhead is close by
            if (ghostAI != null && playerController != null)
            {
                ghostAI.HearNoise(playerController.transform.position, 10.5f);
            }
        }

        public void SetPlayerHiding(bool hiding, string spotName, bool spottedEntering)
        {
            if (hud == null) return;
            hud.SetLockerPeekOverlay(hiding, spotName);
            if (hiding)
            {
                if (spottedEntering)
                {
                    hud.ShowMessage("Dia melihatmu masuk! Cepat keluar!", 3f);
                }
                else if (!hasShownHideTutorial)
                {
                    hasShownHideTutorial = true;
                    hud.ShowMessage($"Bersembunyi di {spotName}. Pastikan senter mati, tekan [E] untuk keluar.", 4.5f);
                }
            }
        }

        public void NotifyLostTrail()
        {
            if (hud != null && CurrentState == GameState.Playing)
            {
                hud.ShowMessage("Sackhead kehilangan jejakmu...", 3f);
            }
        }

        public void TriggerJumpscare(Transform ghostFaceAnchor)
        {
            if (CurrentState != GameState.Playing) return;

            CurrentState = GameState.Jumpscare;
            OnGameStateChanged?.Invoke(CurrentState);

            if (playerController != null)
            {
                if (playerController.IsHidden && playerController.CurrentHidingSpot != null)
                {
                    playerController.CurrentHidingSpot.ForceExitHide();
                }
                playerController.SetControlEnabled(false);
                playerController.LookAtTargetSmooth(ghostFaceAnchor);
            }

            if (audioManager != null)
            {
                audioManager.PlayJumpscare();
            }

            if (hud != null)
            {
                hud.TriggerJumpscareFlash();
            }

            Invoke(nameof(FinishJumpscareToGameOver), 1.35f);
        }

        private void FinishJumpscareToGameOver()
        {
            if (CurrentState != GameState.Jumpscare) return;

            CurrentState = GameState.GameOver;
            OnGameStateChanged?.Invoke(CurrentState);
            LockCursor(false);

            if (hud != null)
            {
                hud.ShowGameOver(KeysCollected, totalKeysRequired);
            }
        }

        public void OnExitDoorUnlocked(Vector3 exitDoorPos)
        {
            if (HasUnlockedExitDoor) return;
            HasUnlockedExitDoor = true;

            // Expand view distance slightly so player sees the towering foggy midnight forest ahead!
            if (Camera.main != null)
            {
                Camera.main.farClipPlane = 62f;
            }

            if (hud != null)
            {
                hud.ShowMessage("PINTU TERBUKA! LARI KELUAR KE TENGAH HUTAN SEKARANG!", 6.5f);
            }

            if (ghostAI != null)
            {
                ghostAI.HearNoise(exitDoorPos, 35f);
            }
        }

        public void TriggerVictory()
        {
            if (CurrentState != GameState.Playing) return;

            CurrentState = GameState.Victory;
            OnGameStateChanged?.Invoke(CurrentState);

            if (playerController != null)
            {
                playerController.SetControlEnabled(false);
            }

            if (ghostAI != null)
            {
                ghostAI.StopGhost();
            }

            if (audioManager != null)
            {
                audioManager.PlayVictory();
            }

            LockCursor(false);

            if (hud != null)
            {
                hud.ShowVictory(ElapsedTime);
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.buildIndex);
        }

        public void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
