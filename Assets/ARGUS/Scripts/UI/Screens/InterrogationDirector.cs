using System;
using Argus.Audio;
using Argus.Data;
using Argus.UI.Puppet;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>
    /// 대화 진행자: 피의자 음성 재생 + 입 움직임 + 심리 신호 + 자막을 한 번에 묶고,
    /// 대사가 끝나면 다음 동작을 이어 부른다. 대사 중에는 Busy.
    /// </summary>
    public class InterrogationDirector
    {
        private const float GapAfterLine = 0.35f;
        private const float PlayerLineSeconds = 1.6f;

        private readonly SuspectData _suspect;
        private readonly SuspectPuppet _puppet;
        private readonly SubtitleBar _subtitle;
        private readonly VisualElement _clock;

        public bool Busy { get; private set; }

        public InterrogationDirector(SuspectData s, SuspectPuppet puppet, SubtitleBar subtitle, VisualElement clock)
        {
            _suspect = s;
            _puppet = puppet;
            _subtitle = subtitle;
            _clock = clock;
        }

        /// <summary>피의자 대사. key = 음성 파일 이름 (s1, r_s2, wrong, q0 ...).</summary>
        public float Say(string key, string text, string tell, Action onDone)
        {
            Busy = true;
            AudioClip clip = VoicePlayer.Load(_suspect.id, key);
            float seconds = clip != null ? clip.length : Mathf.Max(1.6f, (text ?? string.Empty).Length * 0.09f);
            TellKind t = TellParser.Parse(tell);
            _puppet.SetTell(t == TellKind.None ? _puppet.IdleTell : t);
            _puppet.SetSpeaking(true);
            VoicePlayer.Play(clip);
            _subtitle.Show($"{_suspect.name}", text, false, seconds + 0.4f);
            Anim.Delay(_clock, seconds + GapAfterLine, () =>
            {
                _puppet.SetSpeaking(false);
                Busy = false;
                Ui.SafeInvoke(onDone);
            });
            return seconds;
        }

        /// <summary>심문관(플레이어) 대사. 음성 없이 자막만.</summary>
        public void Player(string text, Action onDone)
        {
            Busy = true;
            _subtitle.Show("심문관 (나)", text, true, PlayerLineSeconds);
            Anim.Delay(_clock, PlayerLineSeconds - 0.2f, () =>
            {
                Busy = false;
                Ui.SafeInvoke(onDone);
            });
        }

        /// <summary>
        /// 침묵 압박: 심문관이 말없이 노려본다. 피의자가 신호를 보이며 버티다가 대사 하나를 내뱉는다.
        /// 대사가 비어 있으면 버티기만 하고 끝난다.
        /// </summary>
        public void Pressure(float stareSeconds, Action onDone)
        {
            Busy = true;
            TellKind t = TellParser.Parse(_suspect.pressureTell);
            _puppet.SetTell(t == TellKind.None ? TellKind.EyesDart : t);
            _subtitle.Show("심문관 (나)", "......", true, stareSeconds);
            Anim.Delay(_clock, stareSeconds, () =>
            {
                if (string.IsNullOrEmpty(_suspect.pressure))
                {
                    Busy = false;
                    Settle();
                    Ui.SafeInvoke(onDone);
                    return;
                }
                Say("p", _suspect.pressure, _suspect.pressureTell, onDone);
            });
        }

        /// <summary>말하지 않는 동안의 짧은 반응.</summary>
        public void Glance(string tell, float seconds)
        {
            if (Busy) return;
            _puppet.Glance(TellParser.Parse(tell), seconds);
        }

        public void Settle() => _puppet.ResetTell();

        public void Silence()
        {
            VoicePlayer.Stop();
            _puppet.SetSpeaking(false);
        }
    }
}
