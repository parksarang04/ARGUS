using System;
using UnityEngine;

namespace Argus.Audio
{
    public enum SfxId
    {
        Stamp,
        Click,
        Type,
        Error,
        Paper
    }

    /// <summary>외부 음원 없이 코드로 합성한 효과음. 정식 음원이 생기면 교체한다.</summary>
    public class Sfx : MonoBehaviour
    {
        private const int Rate = 44100;
        private static Sfx _instance;
        private AudioSource _source;
        private AudioClip[] _clips;

        public static void Play(SfxId id, float volume = 1f)
        {
            if (_instance == null || _instance._clips == null) return;
            AudioClip clip = _instance._clips[(int)id];
            if (clip != null) _instance._source.PlayOneShot(clip, volume);
        }

        private void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            try
            {
                _clips = new[] { Make("stamp", 0.45f, StampWave), Make("click", 0.05f, ClickWave),
                    Make("type", 0.03f, TypeWave), Make("error", 0.35f, ErrorWave), Make("paper", 0.25f, PaperWave) };
            }
            catch (Exception e)
            {
                Debug.LogError($"[ARGUS] 효과음 생성 실패: {e.Message}");
            }
        }

        private static AudioClip Make(string name, float seconds, Func<float, System.Random, float> wave)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(wave((float)i / Rate, rng), -1f, 1f);
            AudioClip clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        private static float StampWave(float t, System.Random r)
        {
            float f = 55f + 120f * Mathf.Exp(-t * 35f);
            float body = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 9f);
            return 0.9f * body + 0.45f * Noise(r) * Mathf.Exp(-t * 60f);
        }

        private static float ClickWave(float t, System.Random r) => 0.5f * Noise(r) * Mathf.Exp(-t * 180f);

        private static float TypeWave(float t, System.Random r) =>
            0.35f * (Noise(r) + Mathf.Sin(2f * Mathf.PI * 1800f * t)) * Mathf.Exp(-t * 260f);

        private static float ErrorWave(float t, System.Random r)
        {
            float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 92f * t));
            return 0.35f * sq * Mathf.Exp(-t * 6f) * (t < 0.3f ? 1f : 0f);
        }

        private static float PaperWave(float t, System.Random r) =>
            0.25f * Noise(r) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.25f));
    }
}
