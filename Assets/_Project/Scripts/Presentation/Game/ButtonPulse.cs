using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Adds a gentle breathing scale pulse to a CTA button (e.g. Play button on main menu).
    /// Scale oscillates between baseScale and peakScale at the configured frequency.
    /// </summary>
    public class ButtonPulse : MonoBehaviour
    {
        public float PulseFrequency = 1.2f;
        public float PulseAmplitude = 0.04f;
        public float BaseScale = 1.0f;

        private float _timeOffset;

        private void Start()
        {
            _timeOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float wave = Mathf.Sin((Time.time * PulseFrequency * Mathf.PI * 2f) + _timeOffset);
            float scale = BaseScale + wave * PulseAmplitude;
            transform.localScale = Vector3.one * scale;
        }
    }
}
