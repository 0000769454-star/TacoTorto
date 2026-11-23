using UnityEngine;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Luminária pendurada: balança quase imperceptivelmente e a luz "respira"
    /// com um tremor sutil, como uma lâmpada antiga de salão.
    /// </summary>
    public class LampSway : MonoBehaviour
    {
        [SerializeField] Light[] lights;
        [SerializeField] Renderer bulb;
        [SerializeField] float swayDegrees = 0.55f;
        [SerializeField] float swaySpeed = 0.35f;
        [SerializeField, Range(0f, 0.3f)] float intensityJitter = 0.045f;
        [SerializeField] float emissionIntensity = 3.2f;
        [SerializeField] Color emissionColor = new Color(1f, 0.72f, 0.38f);

        float seed;
        float[] baseIntensity;
        Quaternion baseRot;
        MaterialPropertyBlock block;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            seed = Random.value * 100f;
            baseRot = transform.localRotation;
            baseIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) baseIntensity[i] = lights[i].intensity;
            block = new MaterialPropertyBlock();
        }

        void Update()
        {
            float t = Time.time + seed;
            float sx = Mathf.Sin(t * swaySpeed * 2f) * swayDegrees;
            float sz = Mathf.Sin(t * swaySpeed * 1.6f + 1.3f) * swayDegrees;
            transform.localRotation = baseRot * Quaternion.Euler(sx, 0f, sz);

            float n = (Mathf.PerlinNoise(t * 0.8f, seed) - 0.5f) * 2f;
            float slow = Mathf.Sin(t * 0.25f) * 0.5f;
            float k = 1f + (n * 0.6f + slow * 0.4f) * intensityJitter;
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = baseIntensity[i] * k;

            if (bulb != null)
            {
                bulb.GetPropertyBlock(block);
                block.SetColor(EmissionId, emissionColor * (emissionIntensity * k));
                bulb.SetPropertyBlock(block);
            }
        }
    }
}
