using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame
{
    public class FlashlightController : MonoBehaviour
    {
        [Header("Flashlight Setup")]
        [SerializeField] private Light spotLight;
        [SerializeField] private GameObject handFlashlightMesh;
        [SerializeField] private bool startOwned = false;
        [SerializeField] private bool startEnabled = false;
        [SerializeField] private float baseIntensity = 125f;
        [SerializeField] private HorrorAudioManager audioManager;
        [SerializeField] private HorrorHUD hud;

        public bool HasFlashlight { get; private set; }
        public bool IsOn { get; private set; }
        private float interferenceLevel;
        private float flickerNoiseSeed;

        private void Awake()
        {
            if (spotLight == null)
            {
                spotLight = GetComponentInChildren<Light>();
            }
            flickerNoiseSeed = Random.Range(0f, 100f);
        }

        private void Start()
        {
            HasFlashlight = startOwned;
            if (handFlashlightMesh != null)
            {
                handFlashlightMesh.SetActive(HasFlashlight);
            }
            if (hud != null)
            {
                hud.SetFlashlightVisible(HasFlashlight);
            }
            SetFlashlight(HasFlashlight && startEnabled, playSound: false);
        }

        private void Update()
        {
            if (HorrorGameManager.Instance != null && HorrorGameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.fKey.wasPressedThisFrame)
            {
                if (!HasFlashlight)
                {
                    if (hud != null) hud.ShowMessage("Belum punya senter... cari di luar sel.", 2.2f);
                    return;
                }
                SetFlashlight(!IsOn, playSound: true);
            }

            UpdateInterferenceFlicker();
        }

        public void GiveFlashlight()
        {
            HasFlashlight = true;
            if (handFlashlightMesh != null)
            {
                handFlashlightMesh.SetActive(true);
            }
            if (hud != null)
            {
                hud.SetFlashlightVisible(true);
            }
            SetFlashlight(true, playSound: true);
        }

        public void SetFlashlight(bool state, bool playSound)
        {
            IsOn = HasFlashlight && state;
            if (spotLight != null)
            {
                spotLight.enabled = IsOn;
                spotLight.intensity = baseIntensity;
            }

            if (playSound && audioManager != null)
            {
                audioManager.PlayFlashlightClick();
            }

            if (hud != null)
            {
                hud.UpdateFlashlightState(IsOn);
            }
        }

        public void SetInterferenceLevel(float level)
        {
            interferenceLevel = Mathf.Clamp01(level);
        }

        private void UpdateInterferenceFlicker()
        {
            if (!IsOn || spotLight == null) return;

            if (interferenceLevel > 0.25f)
            {
                float noise = Mathf.PerlinNoise(flickerNoiseSeed, Time.time * (10f + interferenceLevel * 18f));
                float dip = noise < (0.18f + interferenceLevel * 0.28f) ? Random.Range(0.08f, 0.4f) : 1f;
                spotLight.intensity = baseIntensity * dip;
            }
            else
            {
                spotLight.intensity = Mathf.Lerp(spotLight.intensity, baseIntensity, Time.deltaTime * 10f);
            }
        }
    }
}
