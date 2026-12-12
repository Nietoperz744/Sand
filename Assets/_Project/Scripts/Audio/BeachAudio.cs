using UnityEngine;

namespace Sandglass.Audio
{
    /// <summary>
    /// Two generated loops: surf and wind. No audio files are needed for the template
    /// to sound like a beach, and the surf swells slowly so it never loops like a drum.
    /// </summary>
    public class BeachAudio : MonoBehaviour
    {
        const string MuteKey = "sandglass.muted";

        AudioSource _surf;
        AudioSource _wind;

        public bool Muted { get; private set; }

        public bool SurfPlaying => _surf != null && _surf.isPlaying;

        public void Init(float level = 0.35f)
        {
            _surf = gameObject.AddComponent<AudioSource>();
            _surf.clip = MakeSurf(4f);
            _surf.loop = true;
            _surf.volume = level * 0.8f;
            _surf.spatialBlend = 0f;
            _surf.Play();

            var lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 1200f;
            lowPass.lowpassResonanceQ = 0.8f;

            _wind = gameObject.AddComponent<AudioSource>();
            _wind.clip = MakeWind(7f);
            _wind.loop = true;
            _wind.volume = level * 0.35f;
            _wind.spatialBlend = 0f;
            _wind.Play();

            SetMuted(PlayerPrefs.GetInt(MuteKey, 0) == 1);
        }

        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame) Toggle();
        }

        public void Toggle() => SetMuted(!Muted);

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (_surf != null) _surf.mute = muted;
            if (_wind != null) _wind.mute = muted;

            PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        static AudioClip MakeSurf(float seconds)
        {
            const int rate = 22050;
            var length = Mathf.RoundToInt(rate * seconds);
            var data = new float[length];
            var rng = new System.Random(11);
            var low = 0f;

            for (var i = 0; i < length; i++)
            {
                var noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.02f;

                // One slow swell across the whole clip, so the loop seam is a calm moment.
                var swell = 0.45f + 0.55f * Mathf.Sin(i / (float)length * Mathf.PI * 2f - Mathf.PI * 0.5f);
                data[i] = low * 2.6f * swell;
            }

            var clip = AudioClip.Create("Surf", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeWind(float seconds)
        {
            const int rate = 22050;
            var length = Mathf.RoundToInt(rate * seconds);
            var data = new float[length];
            var rng = new System.Random(23);
            var low = 0f;

            for (var i = 0; i < length; i++)
            {
                var noise = (float)rng.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.004f;
                var gust = 0.55f + 0.45f * Mathf.Sin(i / (float)length * Mathf.PI * 2f);
                data[i] = low * 3.2f * gust;
            }

            var clip = AudioClip.Create("Wind", length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
