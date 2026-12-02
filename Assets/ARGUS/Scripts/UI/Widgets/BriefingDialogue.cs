using System;
using System.Collections.Generic;
using Argus.Audio;
using Argus.Data;
using Argus.UI.Room;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 아침 상관 브리핑 (대화형 튜토리얼). 어두운 방, 오른쪽에 상관 초상, 아래 대사창, 가운데 큰 문구.
    /// 대사마다 음성(영어)과 한국어 자막이 나오고, 규칙을 말할 때는 왼쪽에 규칙 메모가 한 장씩 쌓인다.
    /// 클릭: 글자가 찍히는 중이면 끝까지 보여 주고, 다 찍혔으면 다음 대사. ESC 또는 [건너뛰기]로 끝낸다.
    /// </summary>
    public class BriefingDialogue : VisualElement
    {
        private const float CharsPerSec = 28f;
        private const string VoiceId = "supervisor";

        private readonly SpokenLine[] _lines;
        private readonly string[] _rules;
        private readonly Action _onDone;
        private readonly VisualElement _portrait, _headline, _memoColumn;
        private readonly Label _speaker, _text, _next;
        private readonly HashSet<int> _shownRules = new HashSet<int>();
        private int _index = -1;
        private bool _typing, _closed;
        private string _full = string.Empty;
        private float _typeStart;

        public BriefingDialogue(SpokenLine[] lines, string[] rules, Action onDone)
        {
            _lines = lines ?? Array.Empty<SpokenLine>();
            _rules = rules ?? Array.Empty<string>();
            _onDone = onDone;
            Ui.Fill(this);
            focusable = true;
            Add(Backdrop());
            _memoColumn = MemoColumn();
            Add(_memoColumn);
            _portrait = Portrait();
            Add(_portrait);
            _headline = Headline();
            Add(_headline);
            Add(TextBox(out _speaker, out _text, out _next));
            Add(SkipButton());
            Ui.OnClick(this, Advance);
            RegisterCallback<KeyDownEvent>(OnKey);
            schedule.Execute(() => Focus()).StartingIn(50);
            schedule.Execute(Tick).Every(16);
            Anim.Fade(this, 0f, 1f, 0.4f);
            Anim.Delay(this, 0.5f, Advance);
        }

        // ---------- 화면 구성 ----------
        private static VisualElement Backdrop()
        {
            var bg = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(bg);
            bg.style.backgroundColor = Color.black;
            if (RoomArt.Available)
            {
                bg.style.backgroundImage = new StyleBackground(RoomArt.Background);
                bg.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                bg.style.unityBackgroundImageTintColor = new Color(0.32f, 0.32f, 0.33f, 1f);
            }
            return bg;
        }

        private static VisualElement Portrait()
        {
            Texture2D tex = Resources.Load<Texture2D>("PortraitsCut/supervisor");
            if (tex == null) tex = Resources.Load<Texture2D>("Portraits/supervisor");
            var p = new VisualElement { pickingMode = PickingMode.Ignore };
            p.style.position = Position.Absolute;
            p.style.width = 860;
            p.style.height = 860;
            p.style.right = 60;
            p.style.bottom = 0;
            p.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
            if (tex != null) p.style.backgroundImage = new StyleBackground(tex);
            else Debug.LogWarning("[ARGUS] 상관 초상 없음: Resources/PortraitsCut/supervisor");
            p.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            Anim.SlideIn(p, 40f, 0.6f);
            return p;
        }

        private static VisualElement Headline()
        {
            VisualElement h = Ui.Row();
            h.pickingMode = PickingMode.Ignore;
            h.style.position = Position.Absolute;
            h.style.left = 0;
            h.style.right = 0;
            h.style.top = 400;
            h.style.justifyContent = Justify.Center;
            return h;
        }

        private static VisualElement MemoColumn()
        {
            VisualElement c = Ui.Column();
            c.pickingMode = PickingMode.Ignore;
            c.style.position = Position.Absolute;
            c.style.left = 70;
            c.style.top = 70;
            c.style.width = 420;
            return c;
        }

        private static VisualElement TextBox(out Label speaker, out Label text, out Label next)
        {
            VisualElement strip = new VisualElement { pickingMode = PickingMode.Ignore };
            strip.style.position = Position.Absolute;
            strip.style.left = 0;
            strip.style.right = 0;
            strip.style.bottom = 0;
            strip.style.height = 250;
            strip.style.backgroundColor = Ui.WithAlpha(Color.black, 0.72f);
            strip.style.alignItems = Align.Center;
            strip.style.paddingTop = 34;
            speaker = Ui.Text(string.Empty, 20, Ui.FgDim, Ui.FontKind.Mono);
            speaker.pickingMode = PickingMode.Ignore;
            strip.Add(speaker);
            text = Ui.Text(string.Empty, 34, Ui.Fg, Ui.FontKind.Sans);
            text.pickingMode = PickingMode.Ignore;
            text.style.marginTop = 14;
            text.style.maxWidth = 1300;
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.unityTextAlign = TextAnchor.UpperCenter;
            strip.Add(text);
            next = Ui.Text("클릭해서 계속", 16, Ui.FgDim, Ui.FontKind.Mono);
            next.pickingMode = PickingMode.Ignore;
            next.style.position = Position.Absolute;
            next.style.right = 60;
            next.style.bottom = 28;
            strip.Add(next);
            return strip;
        }

        private Label SkipButton()
        {
            Label b = Ui.Button("건너뛰기  >>", Close, 18);
            b.style.position = Position.Absolute;
            b.style.right = 36;
            b.style.top = 30;
            b.style.opacity = 0.75f;
            return b;
        }

        // ---------- 진행 ----------
        private void OnKey(KeyDownEvent e)
        {
            if (e.keyCode == KeyCode.Escape) Close();
            else if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return) Advance();
        }

        private void Advance()
        {
            if (_closed) return;
            if (_typing)
            {
                FinishTyping();
                return;
            }
            _index++;
            if (_index >= _lines.Length) { Close(); return; }
            ShowLine(_lines[_index]);
        }

        private void ShowLine(SpokenLine line)
        {
            try
            {
                VoicePlayer.Stop();
                VoicePlayer.Play(VoicePlayer.Load(VoiceId, line.key));
                _speaker.text = string.IsNullOrEmpty(line.speaker) ? string.Empty : line.speaker;
                _next.style.opacity = 0f;
                _full = line.text ?? string.Empty;
                _text.text = string.Empty;
                _typeStart = Time.realtimeSinceStartup;
                _typing = true;
                ShowHeadline(line.headline);
                if (line.rule >= 0 && line.rule < _rules.Length && _shownRules.Add(line.rule)) AddMemo(line.rule);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>큰 문구. { } 로 감싼 부분은 붉은 글씨로.</summary>
        private void ShowHeadline(string headline)
        {
            _headline.Clear();
            if (string.IsNullOrEmpty(headline)) return;
            string[] parts = headline.Split('{', '}');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                bool red = i % 2 == 1;
                Label l = Ui.Text(parts[i], 76, red ? Ui.Red : Ui.Fg, Ui.FontKind.Serif);
                l.pickingMode = PickingMode.Ignore;
                l.style.textShadow = new TextShadow { offset = new Vector2(3, 3), blurRadius = 8, color = Color.black };
                _headline.Add(l);
            }
            Anim.Fade(_headline, 0f, 1f, 0.35f);
            Anim.Slam(_headline, 0.25f);
        }

        /// <summary>왼쪽 위에 오늘의 규칙 메모를 한 장 더 붙인다.</summary>
        private void AddMemo(int rule)
        {
            VisualElement memo = Ui.Box(Ui.Paper, 18);
            memo.pickingMode = PickingMode.Ignore;
            RoomStyle.Paper(memo, false);
            memo.style.marginBottom = 14;
            memo.style.rotate = new Rotate(Angle.Degrees(rule % 2 == 0 ? -1.5f : 1.2f));
            Label n = Ui.Text($"{rule + 1:00}", 22, Ui.InkSoft, Ui.FontKind.Mono);
            n.pickingMode = PickingMode.Ignore;
            memo.Add(n);
            Label t = Ui.Text(_rules[rule], 26, Ui.Ink, Ui.FontKind.SansBold);
            t.pickingMode = PickingMode.Ignore;
            memo.Add(t);
            _memoColumn.Add(memo);
            Sfx.Play(SfxId.Paper, 0.7f);
            Anim.SlideIn(memo, -20f, 0.3f);
        }

        private void Tick()
        {
            try
            {
                Breathe();
                if (!_typing) return;
                int n = Mathf.FloorToInt((Time.realtimeSinceStartup - _typeStart) * CharsPerSec);
                if (n >= _full.Length) FinishTyping();
                else _text.text = _full.Substring(0, n);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void FinishTyping()
        {
            _typing = false;
            _text.text = _full;
            _next.style.opacity = 1f;
        }

        /// <summary>말하는 동안 숨쉬듯 아주 살짝 커졌다 작아진다.</summary>
        private void Breathe()
        {
            float t = Time.realtimeSinceStartup;
            float talk = VoicePlayer.IsPlaying ? VoicePlayer.Level * 0.01f : 0f;
            float s = 1f + Mathf.Sin(t * 1.4f) * 0.004f + talk;
            _portrait.style.scale = new Scale(new Vector3(s, s, 1f));
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            VoicePlayer.Stop();
            Anim.Fade(this, 1f, 0f, 0.35f, () =>
            {
                RemoveFromHierarchy();
                Ui.SafeInvoke(_onDone);
            });
        }
    }
}
