using System;
using System.Collections.Generic;
using Argus.Core;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 진술 목록과 질문 스트립. [모순]/[모순 없음] 라벨은 이의를 찍은 뒤에만 뜬다 (GDD D.1).
    /// </summary>
    public class StatementPanel : VisualElement
    {
        private readonly Dictionary<Statement, VisualElement> _items = new Dictionary<Statement, VisualElement>();
        private readonly HashSet<Statement> _judged = new HashSet<Statement>();
        private readonly VisualElement _list;
        private Statement _selected;
        private int _count;

        public event Action<Statement> Selected;
        public event Action<Question> QuestionChosen;

        public StatementPanel(SuspectData suspect, bool questionsEnabled)
        {
            style.flexGrow = 1;
            _list = Ui.Column();
            Add(Title("진술"));
            Add(_list);
            float delay = 0f;
            foreach (Statement s in suspect.statements)
            {
                AddStatement(s, delay);
                delay += 0.5f;
            }
            if (questionsEnabled && suspect.questions.Length >= 2) Add(BuildQuestions(suspect.questions));
        }

        public bool IsJudged(Statement s) => s != null && _judged.Contains(s);

        private static Label Title(string t)
        {
            Label l = Ui.Text(t, 18, Ui.FgDim, Ui.FontKind.Mono);
            l.style.letterSpacing = 2;
            l.style.marginBottom = 12;
            return l;
        }

        private void AddStatement(Statement s, float delay)
        {
            _count++;
            VisualElement item = Item($"진술 {_count}", Ui.Panel);
            Label text = Ui.Text(string.Empty, 23, Ui.Fg);
            text.pickingMode = PickingMode.Ignore;
            item.Add(text);
            Ui.OnClick(item, () => OnClick(s));
            _items[s] = item;
            _list.Add(item);
            Anim.Delay(item, delay, () => Anim.Typewriter(text, $"\"{s.text}\"", 45f));
        }

        private static VisualElement Item(string tag, Color bg)
        {
            VisualElement item = Ui.Box(bg, 18);
            item.style.marginBottom = 12;
            Ui.Border(item, 2, Ui.PanelLine);
            Label t = Ui.Text(tag, 15, Ui.FgDim, Ui.FontKind.Mono);
            t.pickingMode = PickingMode.Ignore;
            t.style.marginBottom = 6;
            item.Add(t);
            return item;
        }

        private void OnClick(Statement s)
        {
            if (_judged.Contains(s)) return;
            _selected = _selected == s ? null : s;
            RefreshSelection();
            Selected?.Invoke(_selected);
        }

        public void ClearSelection()
        {
            _selected = null;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            foreach (KeyValuePair<Statement, VisualElement> kv in _items)
            {
                bool on = kv.Key == _selected;
                Ui.Border(kv.Value, 2, on ? Ui.Select : Ui.PanelLine);
                kv.Value.style.backgroundColor = on ? Ui.Hex("#303030") : Ui.Panel;
            }
        }

        public void MarkJudged(Statement s, ObjectionResult r)
        {
            if (s == null || !_items.TryGetValue(s, out VisualElement item)) return;
            _judged.Add(s);
            item.style.opacity = r.IsCorrect ? 1f : 0.6f;
            string label = r.IsCorrect ? "[모순]" : r.Kind == ObjectionKind.Unprovable ? "[증명 불가]" : "[이의 기각]";
            Label tag = Ui.Text(label, 18, r.IsCorrect ? Ui.Red : Ui.FgDim, Ui.FontKind.SansBold);
            tag.style.marginTop = 8;
            tag.pickingMode = PickingMode.Ignore;
            item.Add(tag);
            ClearSelection();
        }

        private VisualElement BuildQuestions(Question[] qs)
        {
            VisualElement box = Ui.Column();
            box.style.marginTop = 18;
            box.Add(Title("질문 (하나만)"));
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.Stretch;
            var cards = new List<VisualElement>();
            for (int i = 0; i < 2; i++)
            {
                Question q = qs[i];
                VisualElement card = QuestionCard(q, i);
                Ui.OnClick(card, () => ChooseQuestion(q, card, cards));
                cards.Add(card);
                row.Add(card);
            }
            box.Add(row);
            return box;
        }

        private static VisualElement QuestionCard(Question q, int index)
        {
            VisualElement card = Ui.Box(Ui.Hex("#e9e4d8"), 14);
            card.style.flexGrow = 1;
            card.style.flexBasis = 0;
            if (index == 0) card.style.marginRight = 12;
            Label l = Ui.Text(q.label, 19, Ui.Ink, Ui.FontKind.Serif);
            l.pickingMode = PickingMode.Ignore;
            card.Add(l);
            Ui.Hover(card, Ui.Select, Ui.Hex("#e9e4d8"));
            return card;
        }

        private void ChooseQuestion(Question q, VisualElement chosen, List<VisualElement> cards)
        {
            if (chosen.ClassListContains("argus-locked")) return;
            foreach (VisualElement c in cards)
            {
                c.AddToClassList("argus-locked");
                c.SetEnabled(false);
                c.style.opacity = c == chosen ? 1f : 0.25f;
            }
            Ui.Border(chosen, 3, Ui.Ink);
            AddAnswer(q);
            QuestionChosen?.Invoke(q);
        }

        private void AddAnswer(Question q)
        {
            VisualElement item = Item("답변", Ui.Hex("#1c1c1c"));
            Label text = Ui.Text(string.Empty, 22, Ui.Fg, Ui.FontKind.Mono);
            text.pickingMode = PickingMode.Ignore;
            item.Add(text);
            _list.Add(item);
            Anim.Typewriter(text, $"\"{q.answer}\"", 40f);
        }
    }
}
