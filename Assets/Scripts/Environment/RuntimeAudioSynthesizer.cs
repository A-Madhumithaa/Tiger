using System.Collections.Generic;
using UnityEngine;

namespace TigerRush
{
    /// <summary>
    /// Generates clean synthesized audio effects at runtime so alerts, drone hum,
    /// tiger calls, and win/loss cues work with zero external asset dependencies.
    /// </summary>
    public class RuntimeAudioSynthesizer : MonoBehaviour
    {
        public static RuntimeAudioSynthesizer Instance { get; private set; }

        private AudioSource _sfxSource;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 0.45f;

            BuildAllClips();
        }

        private void BuildAllClips()
        {
            _clips["drone_toggle"] = CreateToneClip("DroneToggle", 620f, 880f, 0.18f, 0.28f);
            _clips["warning_light"] = CreateToneClip("WarningLight", 520f, 760f, 0.25f, 0.30f);
            _clips["barricade"] = CreateToneClip("Barricade", 220f, 160f, 0.16f, 0.35f);
            _clips["evac_alert"] = CreateSirenClip("EvacAlert", 580f, 920f, 0.75f, 0.35f);
            _clips["tiger_call"] = CreateGrowlClip("TigerCall", 95f, 0.55f, 0.32f);
            _clips["win"] = CreateChordClip("Win", new[] { 523.25f, 659.25f, 783.99f }, 0.8f, 0.35f);
            _clips["lose"] = CreateToneClip("Lose", 310f, 150f, 0.7f, 0.35f);
        }

        public void PlaySfx(string key, float volume = 0.5f)
        {
            if (_sfxSource == null || !_clips.TryGetValue(key, out AudioClip clip) || clip == null) return;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private static AudioClip CreateToneClip(string name, float startFreq, float endFreq, float duration, float amp)
        {
            int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSirenClip(string name, float lowFreq, float highFreq, float duration, float amp)
        {
            int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float mod = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 4f);
                float freq = Mathf.Lerp(lowFreq, highFreq, mod);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Min(1f, t * 10f) * Mathf.Min(1f, (1f - t) * 10f);
                data[i] = Mathf.Sin(phase) * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGrowlClip(string name, float baseFreq, float duration, float amp)
        {
            int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI);
                float sig = Mathf.Sin(2f * Mathf.PI * baseFreq * (i / (float)sampleRate)) * 0.6f
                          + Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.48f) * (i / (float)sampleRate)) * 0.4f;
                float flutter = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 22f * (i / (float)sampleRate));
                data[i] = sig * flutter * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string name, float[] freqs, float duration, float amp)
        {
            int sampleRate = 22050;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Min(1f, t * 12f) * (1f - t);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * (i / (float)sampleRate));
                }
                data[i] = (sum / freqs.Length) * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
