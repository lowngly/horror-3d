using UnityEngine;

namespace HorrorGame
{
    public class FlashlightPickup : MonoBehaviour, IInteractable
    {
        private bool collected;

        public string GetPrompt()
        {
            return "[E] Ambil Senter";
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (collected || interactor == null) return;
            collected = true;

            var fc = interactor.GetComponent<FlashlightController>();
            if (fc != null)
            {
                fc.GiveFlashlight();
            }

            var hud = FindFirstObjectByType<HorrorHUD>();
            if (hud != null)
            {
                hud.ShowMessage("Mendapat Senter! Tekan [F] untuk menyalakan / mematikan.", 4.5f);
            }

            gameObject.SetActive(false);
        }
    }
}
