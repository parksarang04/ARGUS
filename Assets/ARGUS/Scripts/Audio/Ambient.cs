using System;
using System.Collections.Generic;
using UnityEngine;

namespace Argus.Audio
{
    /// <summary>
    /// 깔리는 소리(Resources/Audio). 방 소리 루프(전등 웅웅, 시계 초침), 긴장 드론 루프, 한 번 울리는 효과음
    /// (heartbeat, boom, door, whoosh). 처음 쓸 때 숨은 오브젝트를 하나 만든다.
    /// </summary>
    public class Ambient : MonoBehaviour
    {
        private const float FadeSpeed = 1.5f;   // 초당 볼륨 변화

        private static Ambient _instance;
        private readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        private AudioSource _room, _tension, _shot;
        private float _roomTarget, _tensionTarget;

        private static Ambient I
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("ArgusAmbient");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<Ambient>();
                return _instance;
            }
        }

        private void Awake()
        {
            _room = Loop();
            _tension = Loop();
            _shot = gameObject.AddComponent<AudioSource>();
            _shot.playOnAwake = false;
        }

        private AudioSource Loop()
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.loop = true;
            a.playOnAwake = false;
            a.volume = 0f;
            return a;
        }

        /// <summary>취조실 방 소리. volume 0 이면 서서히 꺼진다.</summary>
        public static void Room(float volume) => I.SetLoop(I._room, "room_loop", volume, true);

        /// <summary>긴장 드론 (침묵 압박, 녹음기 끈 동안). volume 0 이면 서서히 꺼진다.</summary>
        public static void Tension(float volume) => I.SetLoop(I._tension, "tension_loop", volume, false);

        public static void Shot(string name, float volume = 1f)
        {
            try
            {
                AudioClip c = I.Clip(name);
                if (c != null) I._shot.PlayOneShot(c, volume);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public static void StopAll()
        {
            if (_instance == null) return;
            _instance._roomTarget = 0f;
            _instance._tensionTarget = 0f;
        }

        private void SetLoop(AudioSource src, string name, float volume, bool room)
        {
            if (room) _roomTarget = volume;
            else _tensionTarget = volume;
            if (volume <= 0f || src.isPlaying) return;
            src.clip = Clip(name);
            if (src.clip != null) src.Play();
        }

        private AudioClip Clip(string name)
        {
            if (_cache.TryGetValue(name, out AudioClip c)) return c;
            c = Resources.Load<AudioClip>($"Audio/{name}");
            if (c == null) Debug.LogWarning($"[ARGUS] 소리 없음: Resources/Audio/{name}");
            _cache[name] = c;
            return c;
        }

        private void Update()
        {
            Step(_room, _roomTarget);
            Step(_tension, _tensionTarget);
        }

        private static void Step(AudioSource src, float target)
        {
            if (src == null) return;
            src.volume = Mathf.MoveTowards(src.volume, target, FadeSpeed * Time.unscaledDeltaTime);
            if (src.volume <= 0f && target <= 0f && src.isPlaying) src.Stop();
        }
    }
}
