using System;
using System.Collections.Generic;
using Argus.Audio;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 상관의 무전 코칭 (대화형 튜토리얼). 화면 오른쪽 위 작은 무전 창에 그림자 진 상관 초상과 한 줄 대사.
    /// 얼굴을 가리지 않고, 플레이어가 해야 할 일이 생길 때(사건 이름 on)만 한 마디씩 끼어든다.
    /// 피의자 음성과 겹치지 않게 대기열로 순서대로 재생한다.
    /// </summary>
    public class SupervisorRadio : VisualElement
    {
        private const float CharsPerSec = 30f;
        private const float HoldAfter = 2.2f;
        private const string VoiceId = "supervisor";

        private readonly Dictionary<string, List<SpokenLine>> _byEvent = new Dictionary<string, List<SpokenLine>>();
        private readonly HashSet<string> _fired = new HashSet<string>();
        private readonly Queue<SpokenLine> _queue = new Queue<SpokenLine>();
        private readonly Label _text;
        private bool _playing;

        /// <summary>무전 대사를 재생하는 동안 true (피의자 음성 재생을 미룰 때 쓴다).</summary>
        public bool Talking => _playing;

        public SupervisorRadio(SpokenLine[] lines)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.right = 36;
            style.top = 84;
            style.width = 560;
            style.flexDirection = FlexDirection.Row;
            style.backgroundColor = Ui.WithAlpha(Ui.Hex("#0b0c0c"), 0.9f);
            Ui.Border(this, 1, Ui.WithAlpha(Ui.Fg, 0.25f));
            Add(Face());
            VisualElement col = Ui.Column();
            col.pickingMode = PickingMode.Ignore;
            Ui.Pad(col, 14);
            col.style.flexShrink = 1;
            col.style.flexGrow = 1;
            Label who = Ui.Text("심사과장  /  무전", 14, Ui.Red, Ui.FontKind.Mono);
            who.pickingMode = PickingMode.Ignore;
            col.Add(who);
            _text = Ui.Text(string.Empty, 21, Ui.Fg, Ui.FontKind.Sans);
            _text.pickingMode = PickingMode.Ignore;
            _text.style.whiteSpace = WhiteSpace.Normal;
            _text.style.marginTop = 6;
            col.Add(_text);
            Add(col);
            Index(lines);
            style.display = DisplayStyle.None;
        }

        private static VisualElement Face()
        {
            var f = new VisualElement { pickingMode = PickingMode.Ignore };
            f.style.width = 120;
            f.style.height = 120;
            f.style.flexShrink = 0;
            f.style.backgroundColor = Color.black;
            Texture2D t = Resources.Load<Texture2D>("Portraits/supervisor");
            if (t != null) f.style.backgroundImage = new StyleBackground(t);
            f.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            return f;
        }

        private void Index(SpokenLine[] lines)
        {
            foreach (SpokenLine l in lines ?? Array.Empty<SpokenLine>())
            {
                if (string.IsNullOrEmpty(l.on)) continue;
                if (!_byEvent.TryGetValue(l.on, out List<SpokenLine> list)) _byEvent[l.on] = list = new List<SpokenLine>();
                list.Add(l);
            }
        }

        /// <summary>사건이 일어났음을 알린다. 그 사건에 걸린 대사가 있으면 한 번만 재생한다.</summary>
        public void Fire(string evt)
        {
            if (string.IsNullOrEmpty(evt) || !_fired.Add(evt)) return;
            if (!_byEvent.TryGetValue(evt, out List<SpokenLine> list)) return;
            foreach (SpokenLine l in list) _queue.Enqueue(l);
            if (!_playing) Next();
        }

        private void Next()
        {
            if (_queue.Count == 0)
            {
                _playing = false;
                Anim.Fade(this, 1f, 0f, 0.4f, () => style.display = DisplayStyle.None);
                return;
            }
            _playing = true;
            SpokenLine line = _queue.Dequeue();
            style.display = DisplayStyle.Flex;
            style.opacity = 1f;
            Ambient.Shot("whoosh", 0.15f);
            AudioClip clip = VoicePlayer.Load(VoiceId, line.key);
            VoicePlayer.Play(clip);
            string full = line.text ?? string.Empty;
            Anim.Typewriter(_text, full, CharsPerSec);
            float secs = Mathf.Max(clip != null ? clip.length : 0f, full.Length / CharsPerSec);
            Anim.Delay(this, secs + HoldAfter, Next);
        }
    }
}
