using System;
using System.Collections.Generic;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 얼굴 보기 화면 아래에 진술을 한 줄씩 넘겨 보는 띠 (역전재판 신문처럼).
    /// [&lt;] [&gt;] 로 넘기고, 지금 보이는 진술이 [추궁] 대상이다. 새로 나온 숨은 진술은 붉게 표시.
    /// </summary>
    public class StatementCarousel : VisualElement
    {
        private readonly List<Statement> _items = new List<Statement>();
        private readonly HashSet<Statement> _fresh = new HashSet<Statement>();
        private readonly Label _index, _text;
        private int _cur;
        private IVisualElementScheduledItem _revert;
        private readonly Label _prev, _next;

        public event Action<Statement> Changed;
        public Statement Current => _cur >= 0 && _cur < _items.Count ? _items[_cur] : null;
        public int Count => _items.Count;

        public StatementCarousel()
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            Add(_prev = Arrow("<", -1));
            VisualElement mid = Ui.Column();
            mid.style.alignItems = Align.Center;
            mid.style.width = 1100;
            _index = Ui.Text(string.Empty, 15, Ui.FgDim, Ui.FontKind.Mono);
            _text = Ui.Text("녹음기를 켜면 진술이 여기 뜬다", 26, Ui.Fg, Ui.FontKind.Serif);
            _text.style.unityTextAlign = TextAnchor.MiddleCenter;
            _text.style.whiteSpace = WhiteSpace.Normal;
            mid.Add(_index);
            mid.Add(_text);
            Add(mid);
            Add(_next = Arrow(">", 1));
        }

        /// <summary>대사 중에는 넘기기 화살표를 잠근다.</summary>
        public void SetArrows(bool on)
        {
            _prev.SetEnabled(on);
            _next.SetEnabled(on);
            _prev.style.opacity = on ? 1f : 0.3f;
            _next.style.opacity = on ? 1f : 0.3f;
        }

        /// <summary>
        /// 지금 들리는 대사를 띠에 띄운다 (따로 자막 상자를 두지 않음). seconds 뒤 원래 진술로 돌아간다.
        /// </summary>
        public void ShowSpoken(string speaker, string text, bool isPlayer, float seconds)
        {
            _revert?.Pause();
            _index.text = speaker;
            _index.style.color = isPlayer ? Ui.Hex("#b9c4c9") : Ui.Red;
            _text.text = isPlayer ? text : $"\"{text}\"";
            _text.style.color = isPlayer ? Ui.Hex("#b9c4c9") : Ui.Fg;
            _text.style.unityFontStyleAndWeight = isPlayer ? FontStyle.Italic : FontStyle.Normal;
            Anim.Fade(_text, 0.2f, 1f, 0.15f);
            _revert = schedule.Execute(Refresh).StartingIn((long)(Mathf.Max(1f, seconds) * 1000f));
        }

        private Label Arrow(string glyph, int dir)
        {
            Label a = Ui.Button(glyph, () => Step(dir), 28);
            a.style.width = 64;
            a.style.unityTextAlign = TextAnchor.MiddleCenter;
            return a;
        }

        public void ClearItems()
        {
            _items.Clear();
            _fresh.Clear();
            _cur = 0;
            Refresh();
        }

        public void Add(Statement s, bool fresh)
        {
            if (s == null || _items.Contains(s)) return;
            _items.Add(s);
            if (fresh) _fresh.Add(s);
            _cur = _items.Count - 1;
            Refresh();
            Changed?.Invoke(Current);
        }

        public void Step(int dir)
        {
            if (_items.Count == 0) return;
            _cur = (_cur + dir + _items.Count) % _items.Count;
            Refresh();
            Anim.SlideIn(_text, dir * 6f, 0.18f);
            Changed?.Invoke(Current);
        }

        private void Refresh()
        {
            _text.style.color = Ui.Fg;
            _text.style.unityFontStyleAndWeight = FontStyle.Normal;
            Statement s = Current;
            if (s == null) return;
            bool fresh = _fresh.Contains(s);
            _index.text = fresh ? $"숨은 진술  ({_cur + 1}/{_items.Count})" : $"진술 {_cur + 1}/{_items.Count}";
            _index.style.color = fresh ? Ui.Red : Ui.FgDim;
            _text.text = $"\"{s.text}\"";
        }
    }
}
