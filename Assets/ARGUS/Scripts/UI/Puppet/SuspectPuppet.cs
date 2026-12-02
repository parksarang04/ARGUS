using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Puppet
{
    /// <summary>
    /// 테이블 건너편에 앉은 피의자. 배경을 딴 초상 한 장으로
    /// 시선(고개 돌림), 숨쉬기, 심리 신호를 연출한다. 입은 움직이지 않는다.
    /// </summary>
    public class SuspectPuppet : VisualElement
    {
        private readonly float _size;
        private readonly RigData _rig;
        private readonly VisualElement _body;
        private readonly PuppetParts _parts;
        private readonly PuppetMotion _motion = new PuppetMotion();
        private const float TurnShift = 0.022f;   // 시선 방향으로 몸이 옆으로 비키는 폭 (초상 크기 대비)
        private const float TurnDegrees = 2.2f;   // 시선 방향으로 기우는 각도
        private const float TurnSquash = 0.018f;  // 고개를 돌릴 때 가로로 살짝 줄어드는 정도 (원근감)

        private bool _speaking;
        private TellKind _glance = TellKind.None;
        private float _glanceEnd;

        private TellKind _tell;

        /// <summary>지금 보이는 신호. 말하지 않을 때 잠깐 반응(Glance)이 있으면 그게 우선.</summary>
        public TellKind Tell => !_speaking && _glance != TellKind.None && Time.realtimeSinceStartup < _glanceEnd ? _glance : _tell;
        public TellKind IdleTell { get; set; }

        public SuspectPuppet(SuspectData s, float size)
        {
            _size = size;
            _rig = s.rig;
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            _body = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(_body);
            _body.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
            Add(_body);
            Texture2D tex = Resources.Load<Texture2D>($"PortraitsCut/{s.id}");
            _parts = tex != null && _rig != null && _rig.IsValid
                ? PuppetParts.Build(_body, tex, _rig, size)
                : PuppetParts.Fallback(_body, s.id);
            IdleTell = TellParser.Parse(s.idleTell);
            _tell = IdleTell;
            schedule.Execute(Tick).Every(16);
        }

        public void SetTell(TellKind tell) => _tell = tell;
        public void ResetTell() => _tell = IdleTell;
        public void SetSpeaking(bool on) => _speaking = on;

        /// <summary>말하지 않는 동안 잠깐 보이는 반응 (진술/서류를 고를 때 흠칫 등).</summary>
        public void Glance(TellKind tell, float seconds)
        {
            if (tell == TellKind.None) return;
            _glance = tell;
            _glanceEnd = Time.realtimeSinceStartup + Mathf.Max(0.1f, seconds);
        }

        private void Tick()
        {
            try
            {
                float t = Time.realtimeSinceStartup;
                TellKind tell = Tell;
                _motion.Step(tell, t);
                _parts.ApplySweat(tell == TellKind.Sweat, t, _size);
                ApplyBody(tell, t);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void ApplyBody(TellKind tell, float t)
        {
            float rate = tell == TellKind.BreathFast ? 5.5f : 1.6f;
            float amp = tell == TellKind.BreathFast ? 0.012f : 0.005f;
            float breath = 1f + Mathf.Sin(t * rate) * amp;
            float lean = tell == TellKind.StareBack ? 1.025f : 1f;
            float down = tell == TellKind.HeadDown ? _size * 0.02f : tell == TellKind.LipBite ? _size * 0.008f : 0f;
            float rot = tell == TellKind.HeadDown ? 2.5f : tell == TellKind.LipBite ? -1.2f : 0f;
            float jitter = tell == TellKind.Fidget && Mathf.Repeat(t, 0.9f) < 0.35f ? Mathf.Sin(t * 40f) * 3f : 0f;
            _motion.SmoothBody(down, rot, lean);
            Vector2 look = _motion.Look;
            float shiftX = look.x * TurnShift * _size + jitter;
            float shiftY = _motion.Down + Mathf.Max(0f, look.y) * _size * 0.008f;
            float squash = 1f - Mathf.Abs(look.x) * TurnSquash;
            _body.style.translate = new Translate(shiftX, shiftY);
            _body.style.rotate = new Rotate(Angle.Degrees(_motion.Rot + look.x * TurnDegrees));
            _body.style.scale = new Scale(new Vector3(_motion.Lean * squash, _motion.Lean * breath, 1f));
        }
    }

    /// <summary>시선(고개 방향)과 몸 자세의 부드러운 보간 상태.</summary>
    public class PuppetMotion
    {
        public Vector2 Look;
        public float Down, Rot, Lean = 1f;

        private Vector2 _lookTarget;
        private float _nextDart;
        private readonly System.Random _rng = new System.Random();

        public void Step(TellKind tell, float t)
        {
            _lookTarget = TargetFor(tell, t);
            Look = Vector2.Lerp(Look, _lookTarget, tell == TellKind.EyesDart ? 0.25f : 0.06f);
        }

        private Vector2 TargetFor(TellKind tell, float t)
        {
            switch (tell)
            {
                case TellKind.EyesAway: return new Vector2(0.9f, 0.7f);
                case TellKind.HeadDown: return new Vector2(0.2f, 1f);
                case TellKind.StareBack: return Vector2.zero;
                case TellKind.EyesDart:
                    if (t > _nextDart)
                    {
                        _nextDart = t + 0.35f + (float)_rng.NextDouble() * 0.3f;
                        _lookTarget = new Vector2((float)_rng.NextDouble() * 1.6f - 0.8f, (float)_rng.NextDouble() * 0.4f - 0.1f);
                    }
                    return _lookTarget;
                default:
                    return new Vector2(Mathf.Sin(t * 0.4f) * 0.15f, 0.05f);
            }
        }

        public void SmoothBody(float down, float rot, float lean)
        {
            Down = Mathf.Lerp(Down, down, 0.08f);
            Rot = Mathf.Lerp(Rot, rot, 0.08f);
            Lean = Mathf.Lerp(Lean, lean, 0.08f);
        }
    }
}
