using Argus.Core;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>수직 슬라이스 끝: 모은 사실 카드, 처분 결과, 개발용 숨은 값 확인.</summary>
    public class SliceEndScreen : ScreenBase
    {
        public SliceEndScreen(GameFlow flow) : base(flow) { }

        public override void Build()
        {
            VisualElement body = Ui.Row();
            body.style.flexGrow = 1;
            body.style.alignItems = Align.Stretch;
            Ui.Pad(body, 56);
            Root.Add(body);

            VisualElement left = Ui.Column();
            left.style.flexGrow = 1;
            left.style.flexBasis = 0;
            left.style.marginRight = 40;
            body.Add(left);
            Label h = Ui.Text("기록 정리", 48, Ui.Fg, Ui.FontKind.SansBold);
            left.Add(h);
            left.Add(Ui.Text("1장 「문지기들」 2일차까지의 기록이다. 3일차부터 분석 필름이 열린다 (제작 중).", 22, Ui.FgDim));
            left.Add(BuildAftermath());
            left.Add(BuildVerdicts());

            VisualElement right = Ui.Column();
            right.style.width = 640;
            body.Add(right);
            right.Add(BuildFacts());
            right.Add(BuildHidden());
            Label back = Ui.Button("타이틀로", Flow.ShowTitle, 24, true);
            back.style.marginTop = 24;
            back.style.alignSelf = Align.FlexEnd;
            right.Add(back);
        }

        private VisualElement BuildAftermath()
        {
            VisualElement box = Section("2일차 처분의 후속 보고");
            box.style.marginTop = 28;
            foreach (string line in Flow.Session.State.PendingAftermath)
            {
                Label l = Ui.Text(line, 19, Ui.Fg, Ui.FontKind.Serif);
                l.style.marginBottom = 8;
                box.Add(l);
            }
            return box;
        }

        private VisualElement BuildVerdicts()
        {
            VisualElement box = Section("처분 기록");
            box.style.marginTop = 20;
            foreach (DayData day in Flow.Chapter.days)
            {
                foreach (SuspectData s in day.suspects)
                {
                    if (!Flow.Session.State.Verdicts.TryGetValue(s.id, out Verdict v)) continue;
                    box.Add(Ui.Text($"{day.day}일차  {s.name}  -  {VerdictName(v)}", 19, Ui.Fg, Ui.FontKind.Mono));
                }
            }
            return box;
        }

        private VisualElement BuildFacts()
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.height = 560;
            VisualElement box = Section($"사실 카드 {Flow.Session.State.Facts.Count}장");
            foreach (FactCard f in Flow.Session.State.Facts)
            {
                string tag = f.Unverified ? " (미확인)" : string.Empty;
                Label l = Ui.Text($"[{f.Source}{tag}] {f.Text}", 18, f.Unverified ? Ui.FgDim : Ui.Fg);
                l.style.marginBottom = 8;
                box.Add(l);
            }
            scroll.Add(box);
            return scroll;
        }

        private VisualElement BuildHidden()
        {
            GameState s = Flow.Session.State;
            VisualElement box = Section("개발용: 숨은 값");
            box.style.marginTop = 20;
            box.Add(Ui.Text($"상부 신임 {s.Trust}  /  오심 {s.MisjudgeTotal}  /  감찰 기록 {s.Inspection}", 19, Ui.Fg, Ui.FontKind.Mono));
            box.Add(Ui.Text($"가족 상태 {s.Family}  /  누적 부족 {s.Deficit}장  /  이월 {s.RationWallet}장", 19, Ui.Fg, Ui.FontKind.Mono));
            return box;
        }

        private static string VerdictName(Verdict v) => v switch
        {
            Verdict.Release => "석방",
            Verdict.Probation => "보호관찰",
            _ => "구금"
        };
    }
}
