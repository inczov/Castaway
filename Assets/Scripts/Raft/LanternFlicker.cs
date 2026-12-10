using UnityEngine;

namespace Castaway.Raft
{
    /// <summary>Warm, irregular lantern light for the raft stern.</summary>
    public class LanternFlicker : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private float baseIntensity = 1.4f;
        [SerializeField] private float flickerAmount = 0.25f;
        [SerializeField] private float speed = 5f;

        private float seed;

        private void Awake()
        {
            if (targetLight == null)
            {
                targetLight = GetComponent<Light>();
            }
            seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (targetLight == null)
            {
                return;
            }
            float noise = Mathf.PerlinNoise(seed, Time.time * speed);
            targetLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmount;
        }
    }
}
