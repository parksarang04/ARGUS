using System;
using Argus.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Room
{
    /// <summary>
    /// 가상 카메라. 방(피의자) 층과 책상 층 두 개를 움직여 시네마틱 연출을 만든다.
    /// - 얼굴 보기: 방 층을 피의자 얼굴 쪽으로 확대 (Push 천천히 / Snap 순간)
    /// - 책상 보기: 방 층이 위로 빠지고 책상 층이 아래에서 올라온다 (고개를 숙여 서류를 보는 느낌)
    /// - Shake: 화면 흔들림. 모든 값은 매 프레임 합쳐서 한 번에 적용한다.
    /// </summary>
    public class CameraRig
    {
        public const float FaceZoom = 1.12f;
        private const float TiltSeconds = 0.55f;
        private const float DeskLift = 760f;     // 책상 보기에서 방 층이 위로 빠지는 거리

        private readonly VisualElement _room, _desk;
        private float _zoom = 1f, _zoomFrom = 1f, _zoomTo = 1f, _zoomStart, _zoomDur;
        private float _tilt, _tiltTarget;        // 0 = 얼굴, 1 = 책상
        private float _tiltFrom, _tiltStart;
        private bool _settled = true;
        private float _shakeAmp, _shakeEnd, _shakeDur = 0.4f;

        public bool AtDesk => _tiltTarget > 0.5f;
        public event Action<bool> ViewChanged;

        /// <summary>시점 이동이 끝났을 때 (true = 책상).</summary>
        public event Action<bool> Settled;

        /// <param name="room">배경, 피의자, 테이블 앞면이 든 층</param>
        /// <param name="desk">서류, 기록지, 도장이 든 층 (화면 전체 크기)</param>
        /// <param name="focus">확대 중심 (피의자 얼굴 위치, 1920x1080 기준)</param>
        public CameraRig(VisualElement room, VisualElement desk, Vector2 focus)
        {
            _room = room;
            _desk = desk;
            _room.style.transformOrigin = new TransformOrigin(focus.x, focus.y);
            _room.schedule.Execute(Tick).Every(16);
            Apply();
        }

        public void Push(float zoom, float seconds)
        {
            _zoomFrom = _zoom;
            _zoomTo = zoom;
            _zoomStart = Time.realtimeSinceStartup;
            _zoomDur = Mathf.Max(0.01f, seconds);
        }

        public void Snap(float zoom, bool whoosh = true)
        {
            Push(zoom, 0.12f);
            if (whoosh) Ambient.Shot("whoosh", 0.5f);
        }

        public void Shake(float amp, float seconds)
        {
            _shakeAmp = amp;
            _shakeDur = Mathf.Max(0.05f, seconds);
            _shakeEnd = Time.realtimeSinceStartup + _shakeDur;
        }

        public void ToDesk() => SetView(true);
        public void ToFace() => SetView(false);

        private void SetView(bool desk)
        {
            if (AtDesk == desk) return;
            _tiltFrom = _tilt;
            _tiltTarget = desk ? 1f : 0f;
            _tiltStart = Time.realtimeSinceStartup;
            _settled = false;
            Ambient.Shot("whoosh", 0.35f);
            ViewChanged?.Invoke(desk);
        }

        private void Tick()
        {
            try
            {
                float now = Time.realtimeSinceStartup;
                float k = Mathf.Clamp01((now - _zoomStart) / Mathf.Max(0.01f, _zoomDur));
                _zoom = Mathf.Lerp(_zoomFrom, _zoomTo, Anim.EaseOut(k));
                float tk = Mathf.Clamp01((now - _tiltStart) / TiltSeconds);
                _tilt = Mathf.Lerp(_tiltFrom, _tiltTarget, tk);
                Apply();
                if (_settled || tk < 1f) return;
                _settled = true;
                Settled?.Invoke(AtDesk);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>시작과 끝이 모두 부드러운 곡선 (흔들려 보이지 않게).</summary>
        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private void Apply()
        {
            float now = Time.realtimeSinceStartup;
            float shake = now < _shakeEnd ? _shakeAmp * (_shakeEnd - now) / _shakeDur : 0f;
            float sx = Mathf.Sin(now * 53f) * shake, sy = Mathf.Cos(now * 47f) * shake;
            float e = Smooth(_tilt);
            float z = Mathf.Lerp(_zoom, 1.25f, e);
            _room.style.scale = new Scale(new Vector3(z, z, 1f));
            _room.style.translate = new Translate(Mathf.Round(sx), Mathf.Round(-DeskLift * e + sy));
            _desk.style.translate = new Translate(Mathf.Round(sx), Mathf.Round(1080f * (1f - e) + sy));
            _desk.style.display = _tilt > 0.001f ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
