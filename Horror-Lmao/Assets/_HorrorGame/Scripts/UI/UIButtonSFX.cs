using UnityEngine;
using UnityEngine.EventSystems;

namespace HorrorGame
{
    public class UIButtonSFX : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private HorrorAudioManager audioManager;

        private void Awake()
        {
            if (audioManager == null)
            {
                audioManager = FindFirstObjectByType<HorrorAudioManager>();
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (audioManager == null) audioManager = FindFirstObjectByType<HorrorAudioManager>();
            if (audioManager != null) audioManager.PlayUIHover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (audioManager == null) audioManager = FindFirstObjectByType<HorrorAudioManager>();
            if (audioManager != null) audioManager.PlayUIClick();
        }
    }
}
