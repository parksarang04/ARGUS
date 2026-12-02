using System.Collections.Generic;
using Argus.Audio;
using Argus.Data;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>아침: 어제 처분의 후폭풍, 오늘 지시, 상부 쪽지, 가족 사진. (상관 안내는 취조실 무전으로 옮김)</summary>
    public class MorningScreen : ScreenBase
    {
        public MorningScreen(GameFlow flow) : base(flow) { }

        public override void Build()
        {
            Root.Add(new TopBar(Flow.Session));
            VisualElement body = Ui.Row();
            body.style.flexGrow = 1;
            body.style.alignItems = Align.Stretch;
            Ui.Pad(body, 48);
            Root.Add(body);

            VisualElement left = Ui.Column();
            left.style.flexGrow = 1;
            left.style.flexBasis = 0;
            left.style.marginRight = 40;
            body.Add(left);
            BuildBriefing(left, Flow.Session.CurrentDay);

            VisualElement right = Ui.Column();
            right.style.width = 620;
            body.Add(right);
            BuildAftermath(right);
            BuildFamily(right);
            Sfx.Play(SfxId.Paper);
        }

        private void BuildBriefing(VisualElement parent, DayData day)
        {
            Label header = Ui.Text($"{day.day}일차 아침  /  {day.date}", 40, Ui.Fg, Ui.FontKind.SansBold);
            header.style.marginBottom = 28;
            parent.Add(header);
            if (day.rules.Length > 0) parent.Add(RuleCards(day.rules));
            if (day.HasDetainRequest) parent.Add(DetainNote(day.detainRequestNote));
        }

        /// <summary>긴 브리핑 대신 한 줄짜리 규칙 카드 (오늘 새로 배우는 것만).</summary>
        private static VisualElement RuleCards(string[] rules)
        {
            VisualElement wrap = Ui.Column();
            Label t = Ui.Text("오늘의 규칙", 18, Ui.FgDim, Ui.FontKind.Mono);
            t.style.letterSpacing = 2;
            t.style.marginBottom = 12;
            wrap.Add(t);
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.Stretch;
            for (int i = 0; i < rules.Length; i++)
            {
                VisualElement card = RuleCard(i + 1, rules[i]);
                row.Add(card);
                Anim.Delay(card, 0.15f * i, () => Anim.SlideIn(card, 24f, 0.35f));
            }
            wrap.Add(row);
            return wrap;
        }

        private static VisualElement RuleCard(int index, string text)
        {
            VisualElement c = Ui.Box(Ui.Paper, 24);
            c.style.flexGrow = 1;
            c.style.flexBasis = 0;
            c.style.marginRight = 16;
            c.style.minHeight = 170;
            c.style.opacity = 0f;
            c.Add(Ui.Text($"{index:00}", 44, Ui.InkSoft, Ui.FontKind.Mono));
            Label l = Ui.Text(text, 26, Ui.Ink, Ui.FontKind.SansBold);
            l.style.marginTop = 10;
            c.Add(l);
            return c;
        }

        private static VisualElement DetainNote(string note)
        {
            VisualElement n = Ui.Box(Ui.Hex("#efe9da"), 24);
            n.style.marginTop = 28;
            n.style.width = 460;
            n.style.rotate = new Rotate(Angle.Degrees(-2f));
            n.style.borderLeftWidth = 8;
            n.style.borderLeftColor = Ui.Red;
            n.Add(Ui.Text("상부 지시", 18, Ui.Red, Ui.FontKind.SansBold));
            Label body = Ui.Text(note, 22, Ui.Ink, Ui.FontKind.Mono);
            body.style.marginTop = 8;
            n.Add(body);
            Anim.SlideIn(n, 30f, 0.5f);
            return n;
        }

        private void BuildAftermath(VisualElement parent)
        {
            VisualElement box = Section("어제 처분의 후속 보고");
            List<string> lines = Flow.Session.State.PendingAftermath;
            if (lines.Count == 0)
            {
                box.Add(Ui.Text("첫 출근. 아직 처리한 사람이 없다.", 20, Ui.FgDim));
            }
            foreach (string line in lines) box.Add(Clipping(line));
            lines.Clear();
            parent.Add(box);
        }

        private static VisualElement Clipping(string text)
        {
            VisualElement c = Ui.Box(Ui.PaperDim, 14);
            c.style.marginBottom = 10;
            c.Add(Ui.Text(text, 19, Ui.Ink, Ui.FontKind.Serif));
            return c;
        }

        private void BuildFamily(VisualElement parent)
        {
            VisualElement row = Ui.Row();
            row.style.marginTop = 28;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.alignItems = Align.FlexEnd;
            row.Add(new FamilyPhoto(Flow.Session.State.Family));
            row.Add(Ui.Button("취조실로", () => { Sfx.Play(SfxId.Click); Flow.ShowDesk(); }, 26, true));
            parent.Add(row);
        }
    }
}
