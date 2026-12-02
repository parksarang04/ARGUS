using System;
using System.Collections.Generic;
using Argus.Core;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 진술 기록지. 녹음되는 진술이 한 줄씩 타자기로 찍히고, 찍힌 줄을 눌러 [이의] 대상으로 고른다.
    /// [모순]/[기각] 표시는 이의를 찍은 뒤에만 붙는다 (GDD D.1).
    /// 고른 줄에는 체크 표시가 붙고, 줄 옆 [다시 듣기]로 그 진술을 녹음기에서 다시 재생한다.
    /// 추궁 답, 숨은 진술, 라운드 구분선, 녹음기를 끈 동안의 공백도 찍힌다. 길어지면 스크롤된다.
    /// </summary>
    public class TranscriptPaper : VisualElement
    {
        private readonly Dictionary<Statement, VisualElement> _items = new Dictionary<Statement, VisualElement>();
        private readonly Dictionary<Statement, VisualElement> _checks = new Dictionary<Statement, VisualElement>();
        private readonly HashSet<Statement> _judged = new HashSet<Statement>();
        private readonly HashSet<Statement> _ready = new HashSet<Statement>();
        private readonly ScrollView _list;
        private Statement _selected;
        private int _count;

        public event Action<Statement> Selected;
        public event Action<Statement> ReplayRequested;
        public VisualElement List => _list;

        /// <summary>지금 고른 진술 줄 (빨간 실 연결용). 없으면 null.</summary>
        public VisualElement SelectedItem => _selected != null && _items.TryGetValue(_selected, out VisualElement v) ? v : null;

        public TranscriptPaper()
        {
            style.backgroundColor = Ui.Hex("#d8d2c3");
            Ui.Pad(this, 24);
            Label head = Ui.Text("진술 기록지  /  녹음 중 기록", 14, Ui.InkSoft, Ui.FontKind.Mono);
            head.style.borderBottomWidth = 2;
            head.style.borderBottomColor = Ui.Ink;
            head.style.paddingBottom = 8;
            head.style.marginBottom = 10;
            Add(head);
            _list = new ScrollView(ScrollViewMode.Vertical);
            _list.style.flexShrink = 1;
            _list.style.maxHeight = 640;
            Add(_list);
            Add(EmptyHint());
        }

        private Label EmptyHint()
        {
            Label l = Ui.Text("녹음기를 켜면 진술이 여기 기록된다", 15, Ui.InkSoft, Ui.FontKind.Mono);
            l.name = "empty";
            return l;
        }

        public bool IsJudged(Statement s) => s != null && _judged.Contains(s);

        /// <summary>진술 한 줄을 타자기로 찍는다. seconds 동안 타이핑하고 끝나면 고를 수 있다.</summary>
        public void AddStatement(Statement s, float seconds, bool hidden = false)
        {
            this.Q<Label>("empty")?.RemoveFromHierarchy();
            _count++;
            VisualElement item = Line(hidden ? $"숨은 진술 ({_count})" : $"진술 {_count}", out Label text);
            item.style.flexGrow = 1;
            item.style.flexShrink = 1;
            Ui.OnClick(item, () => OnClick(s));
            _items[s] = item;
            _list.Add(StatementRow(s, item));
            _list.schedule.Execute(() => _list.ScrollTo(item)).StartingIn(50);
            string full = $"\"{s.text}\"";
            Anim.Typewriter(text, full, Mathf.Max(12f, full.Length / Mathf.Max(0.6f, seconds)), () => _ready.Add(s));
        }

        public void AddAnswer(string answer, float seconds, string tag = "답변")
        {
            VisualElement item = Line(tag, out Label text);
            item.style.opacity = 0.85f;
            _list.Add(item);
            _list.schedule.Execute(() => _list.ScrollTo(item)).StartingIn(50);
            string full = $"\"{answer}\"";
            Anim.Typewriter(text, full, Mathf.Max(12f, full.Length / Mathf.Max(0.6f, seconds)));
        }

        private VisualElement StatementRow(Statement s, VisualElement item)
        {
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.Center;
            VisualElement check = CheckMark();
            _checks[s] = check;
            row.Add(check);
            row.Add(item);
            Label replay = Ui.Text("다시 듣기", 12, Ui.InkSoft, Ui.FontKind.Mono);
            Ui.Border(replay, 1, Ui.InkSoft);
            replay.style.paddingLeft = 6;
            replay.style.paddingRight = 6;
            replay.style.marginLeft = 6;
            Ui.OnClick(replay, () => OnReplay(s));
            row.Add(replay);
            return row;
        }

        /// <summary>손으로 그은 듯한 체크 표시. 고른 줄에만 보인다.</summary>
        private static VisualElement CheckMark()
        {
            var c = new VisualElement { pickingMode = PickingMode.Ignore };
            c.style.width = 24;
            c.style.height = 24;
            c.style.flexShrink = 0;
            c.style.marginRight = 2;
            c.style.opacity = 0f;
            c.generateVisualContent += ctx =>
            {
                Painter2D p = ctx.painter2D;
                p.strokeColor = Ui.Red;
                p.lineWidth = 3.5f;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(3, 13));
                p.LineTo(new Vector2(9, 20));
                p.LineTo(new Vector2(22, 3));
                p.Stroke();
            };
            return c;
        }

        private void OnReplay(Statement s)
        {
            if (!_ready.Contains(s)) return;
            try
            {
                ReplayRequested?.Invoke(s);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>맨 아래(가장 최근 기록)로 스크롤한다. 숨겨져 있던 동안 쌓인 줄을 보여 줄 때 쓴다.</summary>
        public void ScrollToEnd()
        {
            float h = _list.contentContainer.layout.height;
            if (float.IsNaN(h)) return;
            _list.scrollOffset = new Vector2(0f, h);
        }

        /// <summary>녹음기가 꺼진 동안 한 말: 기록엔 공백으로만 남는다.</summary>
        public void AddOffRecord()
        {
            Label l = Ui.Text("- - -  녹음 중단  - - -", 14, Ui.InkSoft, Ui.FontKind.Mono);
            l.style.marginTop = 6;
            l.style.marginBottom = 6;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            _list.Add(l);
        }

        /// <summary>라운드 구분선.</summary>
        public void AddDivider(string text)
        {
            Label l = Ui.Text(text, 15, Ui.Red, Ui.FontKind.SansBold);
            l.style.marginTop = 10;
            l.style.marginBottom = 6;
            l.style.borderTopWidth = 2;
            l.style.borderTopColor = Ui.Red;
            l.style.paddingTop = 6;
            _list.Add(l);
        }

        private static VisualElement Line(string tag, out Label text)
        {
            VisualElement item = Ui.Column();
            Ui.Pad(item, 8);
            item.style.marginBottom = 4;
            item.style.borderLeftWidth = 4;
            item.style.borderLeftColor = Color.clear;
            Label t = Ui.Text(tag, 12, Ui.InkSoft, Ui.FontKind.Mono);
            t.pickingMode = PickingMode.Ignore;
            item.Add(t);
            text = Ui.Text(string.Empty, 18, Ui.Ink, Ui.FontKind.Serif);
            text.pickingMode = PickingMode.Ignore;
            item.Add(text);
            return item;
        }

        private void OnClick(Statement s)
        {
            if (_judged.Contains(s) || !_ready.Contains(s)) return;
            _selected = _selected == s ? null : s;
            Refresh();
            Selected?.Invoke(_selected);
        }

        public void ClearSelection()
        {
            _selected = null;
            Refresh();
        }

        private void Refresh()
        {
            foreach (KeyValuePair<Statement, VisualElement> kv in _items)
            {
                bool on = kv.Key == _selected;
                kv.Value.style.backgroundColor = on ? Ui.Hex("#c4bba6") : Color.clear;
                kv.Value.style.borderLeftColor = on ? Ui.Ink : Color.clear;
                if (_checks.TryGetValue(kv.Key, out VisualElement check)) check.style.opacity = on ? 1f : 0f;
            }
        }

        public void MarkJudged(Statement s, ObjectionResult r)
        {
            if (s == null || !_items.TryGetValue(s, out VisualElement item)) return;
            _judged.Add(s);
            string label = r.IsCorrect ? "[모순]" : r.Kind == ObjectionKind.Unprovable ? "[증명 불가]" : "[이의 기각]";
            Label tag = Ui.Text(label, 15, r.IsCorrect ? Ui.Red : Ui.InkSoft, Ui.FontKind.SansBold);
            tag.pickingMode = PickingMode.Ignore;
            item.Add(tag);
            if (!r.IsCorrect) item.style.opacity = 0.6f;
            ClearSelection();
        }
    }
}
