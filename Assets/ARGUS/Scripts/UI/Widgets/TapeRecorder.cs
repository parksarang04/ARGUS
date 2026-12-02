using System;
using Argus.Audio;
using Argus.UI.Room;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 테이블 위 릴 녹음기 (그림 Resources/Room/recorder). 그림 속 REC 버튼을 눌러야 심문(진술 녹음)이 시작된다.
    /// 녹음 중에는 REC 버튼에 붉은 불이 들어오고, VU 미터 바늘이 목소리 크기에 따라 흔들린다.
    /// 좌표는 그림(720x510)을 절반 크기로 놓은 기준.
    /// </summary>
    public class TapeRecorder : VisualElement
    {
        private const float W = 360f, H = 255f;
        private const float RewindSeconds = 0.6f;
        private static readonly Rect RecSpot = new Rect(188f, 138f, 32f, 30f);   // 그림 속 REC 버튼
        private static readonly Rect VuWindow = new Rect(138f, 85f, 78f, 24f);   // 그림 속 VU 미터 창

        private readonly VisualElement _button, _glow, _needle;
        private readonly Label _counter;
        private bool _recording;
        private float _rewindUntil, _needleAngle = -48f;
        private int _seconds;

        public event Action RecPressed;
        public VisualElement RecButton => _button;
        public bool IsRecording => _recording;

        public TapeRecorder()
        {
            style.width = W;
            style.height = H;
            Texture2D tex = RoomArt.Tex("recorder");
            if (tex != null) style.backgroundImage = new StyleBackground(tex);
            else style.backgroundColor = Ui.Hex("#1a1a1a");
            _needle = Needle();
            Add(_needle);
            _glow = Spot(RecSpot, Color.clear);
            _glow.pickingMode = PickingMode.Ignore;
            Add(_glow);
            _button = RecHotspot();
            Add(_button);
            _counter = Ui.Text("00:00", 13, Ui.Hex("#d9cfa8"), Ui.FontKind.Mono);
            _counter.pickingMode = PickingMode.Ignore;
            _counter.style.position = Position.Absolute;
            _counter.style.left = 44;
            _counter.style.top = 178;
            _counter.style.rotate = new Rotate(Angle.Degrees(-6f));
            Add(_counter);
            schedule.Execute(Tick).Every(16);
            schedule.Execute(() => { if (_recording) _seconds++; }).Every(1000);
        }

        private static VisualElement Spot(Rect r, Color c)
        {
            var v = new VisualElement();
            v.style.position = Position.Absolute;
            v.style.left = r.x;
            v.style.top = r.y;
            v.style.width = r.width;
            v.style.height = r.height;
            v.style.backgroundColor = c;
            Ui.Radius(v, 5);
            return v;
        }

        private VisualElement RecHotspot()
        {
            VisualElement b = Spot(RecSpot, Color.clear);
            Ui.Border(b, 2, Ui.WithAlpha(Ui.Red, 0.0f));
            Ui.OnClick(b, Press);
            b.RegisterCallback<PointerEnterEvent>(_ => { if (!_recording) Ui.Border(b, 2, Ui.WithAlpha(Ui.Red, 0.9f)); });
            b.RegisterCallback<PointerLeaveEvent>(_ => Ui.Border(b, 2, Ui.WithAlpha(Ui.Red, 0.0f)));
            return b;
        }

        /// <summary>VU 미터 창 안에서만 보이는 바늘 (창 아래쪽 축을 중심으로 회전).</summary>
        private VisualElement Needle()
        {
            VisualElement win = Spot(VuWindow, Color.clear);
            win.pickingMode = PickingMode.Ignore;
            win.style.overflow = Overflow.Hidden;
            win.generateVisualContent += ctx =>
            {
                var pivot = new Vector2(VuWindow.width * 0.5f, VuWindow.height + 14f);
                float rad = (_needleAngle - 90f) * Mathf.Deg2Rad;
                Vector2 tip = pivot + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 34f;
                Painter2D p = ctx.painter2D;
                p.strokeColor = Ui.Hex("#2a1a14");
                p.lineWidth = 1.6f;
                p.BeginPath();
                p.MoveTo(pivot);
                p.LineTo(tip);
                p.Stroke();
            };
            return win;
        }

        private void Press()
        {
            if (_recording) return;
            _recording = true;
            Ui.Border(_button, 2, Ui.WithAlpha(Ui.Red, 0.0f));
            Sfx.Play(SfxId.Click);
            RecPressed?.Invoke();
        }

        /// <summary>테이프를 잠깐 되감는 연출 (바늘이 바닥에 붙고 소리) 후 done 을 부른다. 기록지 [다시 듣기]용.</summary>
        public void Rewind(Action done)
        {
            _rewindUntil = Time.realtimeSinceStartup + RewindSeconds;
            Sfx.Play(SfxId.Type, 0.5f);
            Anim.Delay(this, RewindSeconds, () => Ui.SafeInvoke(done));
        }

        public void Stop() => _recording = false;

        private bool _playing;

        /// <summary>재생 표시 (다시 듣기): 버튼 불이 켜지고 바늘이 소리에 맞춰 흔들린다.</summary>
        public void Playback(bool on) => _playing = on;

        /// <summary>녹음기를 다시 켠다 (끄고 강압 추궁한 뒤).</summary>
        public void Resume()
        {
            if (_recording) return;
            _recording = true;
            Sfx.Play(SfxId.Click);
        }

        private void Tick()
        {
            try
            {
                _counter.text = $"{_seconds / 60:00}:{_seconds % 60:00}";
                bool rewinding = Time.realtimeSinceStartup < _rewindUntil;
                float level = VoicePlayer.IsPlaying ? Mathf.Clamp01(VoicePlayer.Level) : 0f;
                float target = rewinding ? 40f * Mathf.Sin(Time.realtimeSinceStartup * 40f) : -48f + level * 90f;
                _needleAngle = Mathf.Lerp(_needleAngle, target, 0.3f);
                _needle.MarkDirtyRepaint();
                float pulse = 0.55f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 5f);
                _glow.style.backgroundColor = _recording || _playing ? Ui.WithAlpha(Ui.Red, pulse) : Color.clear;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
