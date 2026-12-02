using System;
using UnityEngine;

namespace Argus.Audio
{
    /// <summary>
    /// 피의자 음성 재생. 재생 중 음량(RMS)을 Level 로 내보내 입 모양 움직임(립싱크)에 쓴다.
    /// 음성 파일: Resources/Voice/{피의자 id}/{대사 키}.wav
    /// </summary>
    public class VoicePlayer : MonoBehaviour
    {
        private const int SampleWindow = 256;
        private static VoicePlayer _instance;
        private readonly float[] _samples = new float[SampleWindow];
        private AudioSource _source;
        private float _level;

        /// <summary>0~1 입 벌림 정도 (부드럽게 보정된 값).</summary>
        public static float Level => _instance != null ? _instance._level : 0f;
        public static bool IsPlaying => _instance != null && _instance._source != null && _instance._source.isPlaying;

        public static AudioClip Load(string suspectId, string key)
        {
            if (string.IsNullOrEmpty(suspectId) || string.IsNullOrEmpty(key)) return null;
            return Resources.Load<AudioClip>($"Voice/{suspectId}/{key}");
        }

        /// <summary>음성을 재생하고 길이(초)를 돌려준다. 음성이 없으면 0.</summary>
        public static float Play(AudioClip clip)
        {
            if (_instance == null || clip == null) return 0f;
            try
            {
                _instance._source.Stop();
                _instance._source.clip = clip;
                _instance._source.Play();
                return clip.length;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ARGUS] 음성 재생 실패: {e.Message}");
                return 0f;
            }
        }

        public static void Stop()
        {
            if (_instance != null && _instance._source != null) _instance._source.Stop();
        }

        private void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.volume = 1f;
        }

        private void Update()
        {
            float target = 0f;
            if (_source != null && _source.isPlaying)
            {
                _source.GetOutputData(_samples, 0);
                float sum = 0f;
                for (int i = 0; i < _samples.Length; i++) sum += _samples[i] * _samples[i];
                target = Mathf.Clamp01(Mathf.Sqrt(sum / _samples.Length) * 7f);
            }
            float speed = target > _level ? 30f : 14f;
            _level = Mathf.MoveTowards(_level, target, speed * Time.deltaTime);
        }
    }
}
