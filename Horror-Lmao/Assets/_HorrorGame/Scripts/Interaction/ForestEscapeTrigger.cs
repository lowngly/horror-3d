using UnityEngine;

namespace HorrorGame
{
    public class ForestEscapeTrigger : MonoBehaviour
    {
        private bool triggered;
        private Transform playerTransform;

        private void Start()
        {
            var fps = FindFirstObjectByType<FirstPersonController>();
            if (fps != null) playerTransform = fps.transform;
        }

        private void Update()
        {
            if (triggered || playerTransform == null) return;
            var gm = HorrorGameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || !gm.HasAllKeys) return;

            if (playerTransform.position.z <= transform.position.z + 1.5f)
            {
                triggered = true;
                gm.TriggerVictory();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered) return;
            if (!other.CompareTag("Player") && other.GetComponentInParent<FirstPersonController>() == null)
            {
                return;
            }

            if (HorrorGameManager.Instance != null && HorrorGameManager.Instance.HasAllKeys)
            {
                triggered = true;
                HorrorGameManager.Instance.TriggerVictory();
            }
        }
    }
}
