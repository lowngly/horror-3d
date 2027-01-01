using UnityEngine;

namespace HorrorGame
{
    public class HorrorAudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioSource heartbeatSource;
        [SerializeField] private AudioSource footstepSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("SFX Clips (100% Original Web-Tool + SoundCraft Mastered)")]
        [SerializeField] private AudioClip ambienceLoopClip;
        [SerializeField] private AudioClip heartbeatLoopClip;
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private AudioClip flashlightClickClip;
        [SerializeField] private AudioClip doorOpenClip;
        [SerializeField] private AudioClip doorCloseClip;
        [SerializeField] private AudioClip doorLockedClip;
        [SerializeField] private AudioClip keyPickupClip;
        [SerializeField] private AudioClip chaseStingClip;
        [SerializeField] private AudioClip jumpscareClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip uiHoverClip;
        [SerializeField] private AudioClip uiClickClip;

        private int lastFootstepIndex = -1;
        private float lastHoverSoundTime = -1f;

        private void Start()
        {
            if (ambienceSource != null && ambienceLoopClip != null)
            {
                ambienceSource.clip = ambienceLoopClip;
                ambienceSource.loop = true;
                ambienceSource.volume = 0.52f;
                ambienceSource.Play();
            }

            if (heartbeatSource != null && heartbeatLoopClip != null)
            {
                heartbeatSource.clip = heartbeatLoopClip;
                heartbeatSource.loop = true;
                heartbeatSource.volume = 0f;
                heartbeatSource.Play();
            }
        }

        public void SetHeartbeatIntensity(float intensity)
        {
            if (heartbeatSource == null || heartbeatLoopClip == null) return;
            float clamped = Mathf.Clamp01(intensity);
            heartbeatSource.volume = Mathf.Lerp(0f, 0.72f, clamped);
            heartbeatSource.pitch = Mathf.Lerp(0.88f, 1.38f, clamped);
        }

        public void PlayFootstep(bool sprinting)
        {
            AudioSource src = footstepSource != null ? footstepSource : sfxSource;
            if (src == null || footstepClips == null || footstepClips.Length == 0) return;

            // Anti-repetition random selection across 5 distinct wood floorboard clips
            int idx = Random.Range(0, footstepClips.Length);
            if (footstepClips.Length > 1 && idx == lastFootstepIndex)
            {
                idx = (idx + Random.Range(1, footstepClips.Length)) % footstepClips.Length;
            }
            lastFootstepIndex = idx;

            AudioClip clip = footstepClips[idx];
            if (clip == null) return;

            // Dedicated footstepSource prevents pitch jitter from warbling overlapping doors/keys!
            src.pitch = Random.Range(sprinting ? 1.00f : 0.94f, sprinting ? 1.08f : 1.04f);
            src.PlayOneShot(clip, sprinting ? 0.62f : 0.42f);
        }

        public void PlayFlashlightClick()
        {
            PlayOneShotClean(flashlightClickClip, 0.68f);
        }

        public void PlayDoorToggle(bool opened)
        {
            PlayOneShotClean(opened ? doorOpenClip : (doorCloseClip != null ? doorCloseClip : doorOpenClip), 0.76f);
        }

        public void PlayDoorLocked()
        {
            PlayOneShotClean(doorLockedClip, 0.72f);
        }

        public void PlayKeyPickup()
        {
            PlayOneShotClean(keyPickupClip, 0.80f);
        }

        public void PlayChaseSting()
        {
            PlayOneShotClean(chaseStingClip, 0.78f);
        }

        public void PlayJumpscare()
        {
            PlayOneShotClean(jumpscareClip, 0.92f);
        }

        public void PlayVictory()
        {
            PlayOneShotClean(victoryClip, 0.80f);
        }

        public void PlayUIHover()
        {
            if (Time.unscaledTime - lastHoverSoundTime < 0.12f) return;
            lastHoverSoundTime = Time.unscaledTime;
            PlayOneShotClean(uiHoverClip, 0.55f);
        }

        public void PlayUIClick()
        {
            PlayOneShotClean(uiClickClip, 0.75f);
        }

        private void PlayOneShotClean(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
