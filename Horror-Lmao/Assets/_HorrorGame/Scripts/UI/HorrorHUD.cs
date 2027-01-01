using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame
{
    public class HorrorHUD : MonoBehaviour
    {
        [Header("HUD Elements (Minimalist Horror UI)")]
        [SerializeField] private GameObject gameplayHudRoot;
        [SerializeField] private Text keyCounterText;
        [SerializeField] private Text flashlightText;
        [SerializeField] private Image staminaFillImage;
        [SerializeField] private Text vhsTimestampText;
        [SerializeField] private Text interactPromptText;
        [SerializeField] private Text statusMessageText;
        [SerializeField] private Image crosshairImage;
        [SerializeField] private Image dangerOverlayImage;
        [SerializeField] private Image jumpscareFlashImage;
        [SerializeField] private Image lockerPeekOverlayImage;

        [Header("Main Menu, Intro Controls & End Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private RectTransform mainMenuLogoRect;
        [SerializeField] private Text tapToPlayText;
        [SerializeField] private GameObject introControlsPanel;
        [SerializeField] private Text introContinueText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text gameOverDetailText;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private Text victoryDetailText;

        private float messageTimer;
        private float dangerLevel;
        private float jumpscareFlashAlpha;
        private Vector2 logoBasePos;

        private void Awake()
        {
            if (mainMenuLogoRect != null) logoBasePos = mainMenuLogoRect.anchoredPosition;
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (interactPromptText != null) interactPromptText.text = string.Empty;
            if (statusMessageText != null) statusMessageText.text = string.Empty;
            if (dangerOverlayImage != null)
            {
                dangerOverlayImage.color = new Color(0.55f, 0f, 0f, 0f);
            }
            if (jumpscareFlashImage != null)
            {
                jumpscareFlashImage.color = new Color(0.85f, 0.02f, 0.02f, 0f);
            }
            if (lockerPeekOverlayImage != null)
            {
                lockerPeekOverlayImage.enabled = false;
            }
        }

        private void Update()
        {
            if (mainMenuPanel != null && mainMenuPanel.activeSelf)
            {
                if (tapToPlayText != null)
                {
                    float alpha = 0.42f + 0.58f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.1f));
                    tapToPlayText.color = new Color(0.86f, 0.86f, 0.96f, alpha);
                }
                if (mainMenuLogoRect != null)
                {
                    float floatY = Mathf.Sin(Time.unscaledTime * 1.15f) * 6f;
                    mainMenuLogoRect.anchoredPosition = logoBasePos + new Vector2(0f, floatY);
                }
            }

            if (introControlsPanel != null && introControlsPanel.activeSelf && introContinueText != null)
            {
                float alpha = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.4f));
                introContinueText.color = new Color(0.88f, 0.90f, 0.95f, alpha);
            }

            if (vhsTimestampText != null)
            {
                int totalSec = Mathf.FloorToInt(Time.timeSinceLevelLoad);
                int mins = (14 + totalSec / 60) % 60;
                int secs = totalSec % 60;
                bool blink = Mathf.FloorToInt(Time.time * 1.5f) % 2 == 0;
                string dot = blink ? "●" : " ";
                vhsTimestampText.text = $"{dot} REC  02:{mins:00}:{secs:00}";
            }

            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f && statusMessageText != null)
                {
                    statusMessageText.text = string.Empty;
                }
            }

            if (dangerOverlayImage != null)
            {
                float pulseSpeed = Mathf.Lerp(2.5f, 9f, dangerLevel);
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * pulseSpeed);
                float alpha = dangerLevel * 0.38f * pulse;
                dangerOverlayImage.color = new Color(0.55f, 0f, 0f, alpha);
            }

            if (jumpscareFlashImage != null && jumpscareFlashAlpha > 0f)
            {
                jumpscareFlashAlpha = Mathf.MoveTowards(jumpscareFlashAlpha, 0f, Time.deltaTime * 1.4f);
                jumpscareFlashImage.color = new Color(0.9f, 0.04f, 0.04f, jumpscareFlashAlpha);
            }
        }

        public void SetScreenState(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (introControlsPanel != null) introControlsPanel.SetActive(state == GameState.IntroControls);
            if (gameplayHudRoot != null) gameplayHudRoot.SetActive(state == GameState.Playing);
            if (crosshairImage != null) crosshairImage.enabled = (state == GameState.Playing);
            if (state != GameState.Playing && lockerPeekOverlayImage != null) lockerPeekOverlayImage.enabled = false;
        }

        public void SetLockerPeekOverlay(bool visible, string spotName)
        {
            // Hiding uses 3D locker cutout geometry directly
            if (lockerPeekOverlayImage != null) lockerPeekOverlayImage.enabled = false;
            if (crosshairImage != null && HorrorGameManager.Instance != null &&
                HorrorGameManager.Instance.CurrentState == GameState.Playing)
            {
                crosshairImage.enabled = !visible;
            }
        }

        public void SetIntroControlsVisible(bool visible)
        {
            SetScreenState(visible ? GameState.IntroControls : GameState.Playing);
        }

        public void OnTapToPlayClicked()
        {
            if (HorrorGameManager.Instance != null)
            {
                HorrorGameManager.Instance.OnMainMenuPlayClicked();
            }
        }

        public void UpdateKeyCount(int collected, int required)
        {
            if (keyCounterText != null)
            {
                keyCounterText.text = $"KUNCI  {collected}/{required}";
                keyCounterText.color = collected >= required
                    ? new Color(0.48f, 0.96f, 0.56f)
                    : new Color(0.96f, 0.86f, 0.50f);
            }
        }

        public void SetFlashlightVisible(bool visible)
        {
            if (flashlightText != null)
            {
                flashlightText.gameObject.SetActive(visible);
            }
        }

        public void UpdateFlashlightState(bool isOn)
        {
            if (flashlightText != null)
            {
                flashlightText.text = "[F] Senter";
                flashlightText.color = isOn
                    ? new Color(0.96f, 0.92f, 0.72f, 0.95f)
                    : new Color(0.45f, 0.48f, 0.56f, 0.68f);
            }
        }

        public void UpdateStamina(float normalized, bool exhausted, bool crouching)
        {
            if (staminaFillImage == null) return;
            staminaFillImage.fillAmount = Mathf.Clamp01(normalized);
            staminaFillImage.color = exhausted
                ? new Color(0.92f, 0.22f, 0.24f)
                : (crouching ? new Color(0.48f, 0.82f, 0.92f) : new Color(0.90f, 0.82f, 0.54f));
        }

        public void SetInteractPrompt(string prompt, bool hasTarget)
        {
            if (interactPromptText != null)
            {
                interactPromptText.text = prompt;
            }
            if (crosshairImage != null)
            {
                crosshairImage.rectTransform.sizeDelta = hasTarget ? new Vector2(10f, 10f) : new Vector2(6f, 6f);
                crosshairImage.color = hasTarget ? new Color(1f, 0.88f, 0.4f, 0.95f) : new Color(1f, 1f, 1f, 0.65f);
            }
        }

        public void ShowMessage(string message, float duration)
        {
            if (statusMessageText == null) return;
            statusMessageText.text = message;
            messageTimer = duration;
        }

        public void SetDangerLevel(float level)
        {
            dangerLevel = Mathf.Clamp01(level);
        }

        public void TriggerJumpscareFlash()
        {
            jumpscareFlashAlpha = 0.78f;
            SetInteractPrompt(string.Empty, false);
        }

        public void ShowGameOver(int keysCollected, int totalKeys)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (gameOverDetailText != null)
            {
                gameOverDetailText.text = $"Kunci terkumpul: {keysCollected} / {totalKeys}\nTekan [R] atau klik tombol untuk coba lagi.";
            }
        }

        public void ShowVictory(float elapsedSeconds)
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (victoryDetailText != null)
            {
                int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
                int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
                victoryDetailText.text = $"Kamu berhasil kabur ke tengah hutan dalam {mins:00}:{secs:00}!\nTekan [R] atau klik tombol untuk main lagi.";
            }
        }

        public void OnRestartButtonClicked()
        {
            if (HorrorGameManager.Instance != null)
            {
                HorrorGameManager.Instance.RestartGame();
            }
        }
    }
}
