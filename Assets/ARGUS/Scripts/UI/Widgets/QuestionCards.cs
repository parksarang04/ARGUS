using System;
using System.Collections.Generic;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>테이블 위 질문 카드 2장. 하나를 고르면 나머지는 잠긴다 (2일차부터).</summary>
    public class QuestionCards : VisualElement
    {
        private readonly List<VisualElement> _cards = new List<VisualElement>();
        private bool _used;

        public event Action<int, Question> Chosen;

        public QuestionCards(Question[] qs)
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Stretch;
            for (int i = 0; i < 2 && i < qs.Length; i++)
            {
                int idx = i;
                Question q = qs[i];
                VisualElement card = Card(q.label, i);
                Ui.OnClick(card, () => Choose(idx, q, card));
                _cards.Add(card);
                Add(card);
            }
            SetEnabled(false);
            style.opacity = 0f;
        }

        public void Reveal()
        {
            SetEnabled(true);
            Anim.SlideIn(this, 20f, 0.35f);
        }

        private static VisualElement Card(string label, int index)
        {
            VisualElement c = Ui.Box(Ui.Hex("#e9e4d8"), 14);
            c.style.flexGrow = 1;
            c.style.flexBasis = 0;
            if (index == 0) c.style.marginRight = 12;
            c.style.rotate = new Rotate(Angle.Degrees(index == 0 ? -1.5f : 1.2f));
            Label tag = Ui.Text("질문", 12, Ui.InkSoft, Ui.FontKind.Mono);
            tag.pickingMode = PickingMode.Ignore;
            c.Add(tag);
            Label l = Ui.Text(label, 18, Ui.Ink, Ui.FontKind.Serif);
            l.pickingMode = PickingMode.Ignore;
            c.Add(l);
            Ui.Hover(c, Ui.Select, Ui.Hex("#e9e4d8"));
            return c;
        }

        private void Choose(int idx, Question q, VisualElement chosen)
        {
            if (_used) return;
            _used = true;
            foreach (VisualElement c in _cards)
            {
                c.SetEnabled(false);
                c.style.opacity = c == chosen ? 1f : 0.25f;
            }
            Ui.Border(chosen, 3, Ui.Ink);
            Chosen?.Invoke(idx, q);
        }
    }
}
