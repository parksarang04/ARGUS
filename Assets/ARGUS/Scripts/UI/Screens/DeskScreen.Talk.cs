using System;
using Argus.Audio;
using Argus.Core;
using Argus.Data;
using Argus.UI.Puppet;
using Argus.UI.Room;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>얼굴 보기 행동: 녹음, 진술 재생, 추궁(압박/회유/강압), 침묵, 녹음기 끄기, 다시 듣기.</summary>
    public partial class DeskScreen
    {
        private const float StareSeconds = 2.8f;
        private Label _pressButton, _stanceButton, _silenceButton, _recButton, _deskButton;
        private VisualElement _controls;
        private Stance _stance = Stance.Pressure;
        private bool _heard, _busy;
        private int _pressCount;

        private VisualElement BuildFaceControls()
        {
            _controls = Ui.Column();
            _controls.style.position = Position.Absolute;
            _controls.style.left = 0;
            _controls.style.right = 0;
            _controls.style.bottom = 24;
            _controls.style.alignItems = Align.Center;
            _carousel = new StatementCarousel();
            _controls.Add(_carousel);
            VisualElement row = Ui.Row();
            row.style.marginTop = 14;
            row.Add(_pressButton = ActionButton("[추궁]", OnPress, Ui.Red));
            row.Add(_stanceButton = ActionButton(StanceLabel(), ToggleStance, Ui.Fg));
            row.Add(_silenceButton = ActionButton("[침묵]", OnSilence, Ui.FgDim));
            row.Add(_recButton = ActionButton("[녹음 끄기]", ToggleRecorder, Ui.FgDim));
            row.Add(_deskButton = ActionButton("서류 보기", () => _cam.ToDesk(), Ui.Fg));
            _controls.Add(row);
            return _controls;
        }

        private static Label ActionButton(string text, Action onClick, Color color)
        {
            Label b = Ui.Button(text, onClick, 22);
            b.style.color = color;
            b.style.height = 58;
            b.style.minWidth = 150;
            b.style.marginLeft = 6;
            b.style.marginRight = 6;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            RoomStyle.Metal(b);
            return b;
        }

        /// <summary>추궁/접근/침묵/녹음 버튼과 넘기기만 잠근다. [서류 보기]는 언제나 누를 수 있다.</summary>
        private void SetActionsEnabled(bool on)
        {
            foreach (Label b in new[] { _pressButton, _stanceButton, _silenceButton, _recButton })
            {
                b.SetEnabled(on);
                b.style.opacity = on ? 1f : 0.35f;
            }
            _carousel.SetArrows(on);
        }

        /// <summary>피의자 대사 한 줄: 시네마 바, 천천히 다가가는 카메라, 끝나면 조작 복귀.</summary>
        private float SayLine(string key, string text, string tell, Action done)
        {
            _busy = true;
            SetActionsEnabled(false);
            _fx.Bars(true);
            float secs = _director.Say(key, text, tell, () =>
            {
                _fx.Bars(false);
                _cam.Push(CameraRig.FaceZoom, 0.8f);
                _busy = false;
                if (_heard && !_decided) SetActionsEnabled(true);
                Ui.SafeInvoke(done);
            });
            _cam.Push(CameraRig.FaceZoom + 0.08f, secs);
            return secs;
        }

        // ---------- 녹음 -> 라운드 진술 ----------
        private void OnRec()
        {
            CoachFire("rec");
            _prompt.text = "녹음 중...";
            PlayRound(_iq.CurrentStatements, 0);
        }

        private void PlayRound(Statement[] list, int i)
        {
            if (_decided) return;
            if (i >= list.Length) { OnRoundHeard(); return; }
            Statement st = list[i];
            float secs = SayLine(st.id, st.text, st.tell, () => PlayRound(list, i + 1));
            _paper.AddStatement(st, secs);
            _carousel.Add(st, false);
        }

        private void OnRoundHeard()
        {
            _heard = true;
            _director.Settle();
            _questions?.Reveal();
            SetActionsEnabled(!_iq.Confessed);
            _prompt.text = "진술을 넘겨 보며 [추궁]으로 흔들어라. 모순은 서류 보기에서 [이의]";
            CoachFire(_iq.Round == 0 ? "recorded" : "round2");
        }

        // ---------- 추궁 ----------
        private void OnPress()
        {
            if (_busy || _decided) return;
            Statement st = _carousel.Current;
            PressOutcome r = _iq.Press(st, _stance, out Statement revealed);
            if (r == PressOutcome.Silent) { Hint(_iq.ClammedUp ? "입을 닫았다. 이제 처분만 남았다." : "더 캐낼 게 없다.", _pressButton); return; }
            if (!_iq.RecorderOn) { Session.Coerce(); _paper.AddOffRecord(); }
            if (r == PressOutcome.Deflected) { Deflect(); return; }
            _pressCount++;
            _cam.Snap(CameraRig.FaceZoom + 0.22f);
            _cam.Shake(6f, 0.3f);
            float secs = SayLine("x_" + st.id, st.press, st.pressTell, () => AfterShaken(revealed));
            if (_iq.RecorderOn) _paper.AddAnswer(st.press, secs, "추궁");
            Session.PressFact(_suspect, st);
            _tray.Refresh(true);
        }

        private void Deflect()
        {
            Sfx.Play(SfxId.Error, 0.4f);
            CoachFire("deflect");
            SayLine("deflect", _suspect.deflect, _suspect.idleTell, null);
        }

        private void AfterShaken(Statement revealed)
        {
            if (revealed == null) { if (_pressCount >= 2) CoachFire("desk"); return; }
            Ambient.Shot("heartbeat", 0.8f);
            _cam.Snap(CameraRig.FaceZoom + 0.3f);
            StampFx.Toast(Root, "숨은 진술이 나왔다", Ui.Red, 2f);
            float secs = SayLine(revealed.id, revealed.text, revealed.tell, () => CoachFire("desk"));
            _carousel.Add(revealed, true);
            _paper.AddStatement(revealed, secs, true);
            CoachFire("reveal");
        }

        private void ToggleStance()
        {
            if (!_iq.RecorderOn) return;
            _stance = _stance == Stance.Pressure ? Stance.Comfort : Stance.Pressure;
            _stanceButton.text = StanceLabel();
            Sfx.Play(SfxId.Click, 0.6f);
        }

        private string StanceLabel() => !_iq.RecorderOn ? "강압" : _stance == Stance.Pressure ? "접근: 압박" : "접근: 회유";

        // ---------- 침묵, 녹음기 ----------
        private void OnSilence()
        {
            if (_busy || _decided) return;
            if (!_iq.UseSilence()) { Hint("같은 수는 두 번 안 통한다.", _silenceButton); return; }
            _silenceButton.style.opacity = 0.4f;
            _fx.Vignette(true);
            Ambient.Tension(0.5f);
            _cam.Push(1.55f, StareSeconds);
            for (int i = 0; i < 3; i++) Anim.Delay(Root, i * 0.9f, () => Ambient.Shot("heartbeat", 0.9f));
            Anim.Delay(Root, StareSeconds, AfterSilence);
            _subtitle.Show("심문관 (나)", "......", true, StareSeconds);
            _puppet.SetTell(TellParser.Parse(_suspect.pressureTell));
            SetActionsEnabled(false);
        }

        private void AfterSilence()
        {
            _fx.Vignette(!_iq.RecorderOn);
            Ambient.Tension(_iq.RecorderOn ? 0f : 0.35f);
            if (string.IsNullOrEmpty(_suspect.pressure)) { _director.Settle(); SetActionsEnabled(true); return; }
            float secs = SayLine("p", _suspect.pressure, _suspect.pressureTell, _director.Settle);
            if (_iq.RecorderOn) _paper.AddAnswer(_suspect.pressure, secs, "침묵 뒤");
        }

        private void ToggleRecorder()
        {
            if (_busy || _decided) return;
            _iq.RecorderOn = !_iq.RecorderOn;
            if (_iq.RecorderOn) _recorder.Resume(); else _recorder.Stop();
            _recButton.text = _iq.RecorderOn ? "[녹음 끄기]" : "[녹음 켜기]";
            _recButton.style.color = _iq.RecorderOn ? Ui.FgDim : Ui.Red;
            _stanceButton.text = StanceLabel();
            _fx.Vignette(!_iq.RecorderOn);
            Ambient.Tension(_iq.RecorderOn ? 0f : 0.35f);
            if (!_iq.RecorderOn) CoachFire("recorderOff");
        }

        // ---------- 다시 듣기 (기록지): 화면 이동 없이 책상 위 녹음기로 음성만 ----------
        private void OnReplay(Statement st)
        {
            if (_decided || _busy) return;
            _busy = true;
            _deskRecorder.Rewind(() =>
            {
                AudioClip clip = VoicePlayer.Load(_suspect.id, st.id);
                float secs = clip != null ? clip.length : Mathf.Max(1.6f, st.text.Length * 0.09f);
                _deskRecorder.Playback(true);
                VoicePlayer.Play(clip);
                _deskCaption.text = $"재생 중  \"{st.text}\"";
                _deskCaption.style.display = DisplayStyle.Flex;
                Anim.Delay(Root, secs + 0.3f, EndReplay);
            });
        }

        private void EndReplay()
        {
            _deskRecorder.Playback(false);
            _deskCaption.style.display = DisplayStyle.None;
            _busy = false;
        }

        private void Hint(string text, VisualElement target)
        {
            Sfx.Play(SfxId.Error, 0.5f);
            if (target != null) Anim.Shake(target, 0.25f, 6f);
            StampFx.Toast(Root, text, Ui.FgDim, 2.2f);
        }
    }
}
