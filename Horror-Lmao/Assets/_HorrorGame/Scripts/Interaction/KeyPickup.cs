using UnityEngine;

namespace HorrorGame
{
    public class KeyPickup : MonoBehaviour, IInteractable
    {
        [Header("Key / Tool Info")]
        [SerializeField] private string keyLabel = "Kunci Tua";
        [SerializeField] private bool isCellKey;
        [SerializeField] private float rotateSpeed = 0f;
        [SerializeField] private float bobAmplitude = 0f;
        [SerializeField] private float bobSpeed = 2.0f;

        [Header("Randomized Hidden Spawn Spots")]
        [SerializeField] private Vector3[] alternatePositions;
        [SerializeField] private Vector3[] alternateEulers;

        private Vector3 startPos;
        private bool collected;

        private void Start()
        {
            if (alternatePositions != null && alternatePositions.Length > 0)
            {
                int idx = Random.Range(0, alternatePositions.Length);
                transform.position = alternatePositions[idx];
                if (alternateEulers != null && idx < alternateEulers.Length)
                {
                    transform.rotation = Quaternion.Euler(alternateEulers[idx]);
                }
            }
            startPos = transform.position;
        }

        private void Update()
        {
            if (collected) return;

            if (rotateSpeed > 0.01f)
            {
                transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            }
            if (bobAmplitude > 0.001f)
            {
                float y = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
                transform.position = new Vector3(startPos.x, y, startPos.z);
            }
        }

        public string GetPrompt()
        {
            return $"[E] Ambil {keyLabel}";
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (collected) return;
            collected = true;

            if (HorrorGameManager.Instance != null)
            {
                if (isCellKey)
                {
                    HorrorGameManager.Instance.CollectCellKey(keyLabel);
                }
                else
                {
                    HorrorGameManager.Instance.CollectKey(keyLabel);
                }
            }

            gameObject.SetActive(false);
        }
    }
}
