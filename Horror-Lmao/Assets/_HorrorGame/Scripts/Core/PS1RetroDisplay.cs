using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HorrorGame
{
    /// <summary>
    /// Authentic Puppet Combo / Haunted PS1 Display:
    /// Renders Main Camera to low-res 384x216 Point-filtered RenderTexture + Bayer 4x4 Dither + VHS tracking glitch.
    /// Press [P] in Play Mode to toggle PS1/VHS mode on/off.
    /// </summary>
    public class PS1RetroDisplay : MonoBehaviour
    {
        [Header("PS1 Resolution Settings")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private RawImage displayImage;
        [SerializeField] private int renderWidth = 480;
        [SerializeField] private int renderHeight = 270;
        [SerializeField] private bool ps1ModeEnabled = true;

        private RenderTexture ps1RT;
        private float currentTerror;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void OnEnable()
        {
            ApplyMode();
        }

        private void OnDisable()
        {
            ReleaseRT();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame)
            {
                ps1ModeEnabled = !ps1ModeEnabled;
                ApplyMode();
            }

            if (displayImage != null && displayImage.material != null)
            {
                displayImage.material.SetFloat("_TerrorIntensity", currentTerror);
            }
        }

        public void SetTerrorIntensity(float intensity)
        {
            currentTerror = Mathf.Clamp01(intensity);
        }

        public void ApplyMode()
        {
            if (targetCamera == null || displayImage == null) return;

            if (ps1ModeEnabled)
            {
                EnsureRT();
                targetCamera.targetTexture = ps1RT;
                displayImage.texture = ps1RT;
                displayImage.gameObject.SetActive(true);
                if (displayImage.material != null)
                {
                    displayImage.material.SetVector("_PixelRes", new Vector4(renderWidth, renderHeight, 0f, 0f));
                    displayImage.material.SetFloat("_TerrorIntensity", currentTerror);
                }
            }
            else
            {
                targetCamera.targetTexture = null;
                displayImage.gameObject.SetActive(false);
            }
        }

        private void EnsureRT()
        {
            if (ps1RT != null && ps1RT.width == renderWidth && ps1RT.height == renderHeight) return;
            ReleaseRT();

            // Use sRGB ARGB32 (NOT DefaultHDR Linear) so RawImage UI displays exact brightness without crushing darks!
            ps1RT = new RenderTexture(renderWidth, renderHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            ps1RT.name = "PS1_LowRes_RT";
            ps1RT.filterMode = FilterMode.Point;
            ps1RT.antiAliasing = 1;
            ps1RT.useMipMap = false;
            ps1RT.Create();
        }

        private void ReleaseRT()
        {
            if (targetCamera != null && targetCamera.targetTexture == ps1RT)
            {
                targetCamera.targetTexture = null;
            }
            if (ps1RT != null)
            {
                ps1RT.Release();
                Destroy(ps1RT);
                ps1RT = null;
            }
        }
    }
}
