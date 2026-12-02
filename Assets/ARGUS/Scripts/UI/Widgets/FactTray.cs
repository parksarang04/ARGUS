using System.Collections.Generic;
using Argus.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 모은 사실 카드 트레이. 확정 사실은 검정 활자 메모, 미확인 진술은 흐린 테두리 (GDD D.1).
    /// </summary>
    public class FactTray : VisualElement
    {
        private const int Visible = 3;
        private readonly GameSession _session;
        private readonly Label _count;
        private readonly VisualElement _list;

        public FactTray(GameSession session)
        {
            _session = session;
            style.marginTop = 18;
            VisualElement head = Ui.Row();
            head.style.justifyContent = Justify.SpaceBetween;
            head.Add(Ui.Text("사실 카드", 18, Ui.FgDim, Ui.FontKind.Mono));
            _count = Ui.Text(string.Empty, 18, Ui.FgDim, Ui.FontKind.Mono);
            head.Add(_count);
            Add(head);
            _list = Ui.Column();
            _list.style.marginTop = 10;
            Add(_list);
            Refresh(false);
        }

        public void Refresh(bool animateNewest)
        {
            List<FactCard> facts = _session.State.Facts;
            _count.text = $"{facts.Count}장";
            _list.Clear();
            int start = Mathf.Max(0, facts.Count - Visible);
            for (int i = facts.Count - 1; i >= start; i--)
            {
                VisualElement card = Card(facts[i]);
                _list.Add(card);
                if (animateNewest && i == facts.Count - 1) Anim.SlideIn(card, -30f, 0.35f);
            }
            if (facts.Count == 0) _list.Add(Ui.Text("아직 없음", 17, Ui.FgDim));
        }

        private static VisualElement Card(FactCard f)
        {
            VisualElement c = Ui.Box(f.Unverified ? Ui.Hex("#2a2a2a") : Ui.Paper, 12);
            c.style.marginBottom = 8;
            if (f.Unverified) Ui.Border(c, 1, Ui.FgDim);
            Color ink = f.Unverified ? Ui.Fg : Ui.Ink;
            string tag = f.Unverified ? $"{f.Source}  /  미확인" : f.Source;
            c.Add(Ui.Text(tag, 13, f.Unverified ? Ui.FgDim : Ui.InkSoft, Ui.FontKind.Mono));
            Label t = Ui.Text(f.Text, 16, ink);
            t.style.marginTop = 4;
            c.Add(t);
            return c;
        }
    }
}
