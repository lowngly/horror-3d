using UnityEngine;

namespace HorrorGame
{
    public class FlickeringLight : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private float baseIntensity = 3.2f;
        [SerializeField] private float minMultiplier = 0.25f;
        [SerializeField] private float flickerSpeed = 6.5f;

        private float seed;

        private void Awake()
        {
            if (targetLight == null) targetLight = GetComponent<Light>();
            seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (targetLight == null) return;
            float n = Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
            float mult = n < 0.22f ? minMultiplier : Mathf.Lerp(0.75f, 1.05f, n);
            targetLight.intensity = baseIntensity * mult;
        }
    }
}
