using System.Collections.Generic;
using Argus.Audio;
using Argus.Core;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>일과 정산: 배급표 수입 내역과 지출 선택 (식량, 난방, 노라의 약, 기타).</summary>
    public class DayEndScreen : ScreenBase
    {
        private DaySettlement _settlement;
        private bool[] _paid;
        private readonly List<VisualElement> _expenseRows = new List<VisualElement>();
        private Label _remain;
        private VisualElement _right;
        private bool _closed;

        public DayEndScreen(GameFlow flow) : base(flow) { }

        public override void Build()
        {
            _settlement = Flow.Session.Settle();
            _paid = DefaultPaid(_settlement.Total);
            Root.Add(new TopBar(Flow.Session));
            VisualElement body = Ui.Row();
            body.style.flexGrow = 1;
            body.style.alignItems = Align.FlexStart;
            body.style.justifyContent = Justify.Center;
            Ui.Pad(body, 48);
            Root.Add(body);
            body.Add(BuildSlip());
            _right = Ui.Column();
            _right.style.width = 560;
            _right.style.marginLeft = 48;
            body.Add(_right);
            BuildDecision();
            Sfx.Play(SfxId.Paper);
        }

        private static bool[] DefaultPaid(int money)
        {
            var paid = new bool[RationLedger.Expenses.Length];
            int left = money;
            for (int i = 0; i < paid.Length; i++)
            {
                paid[i] = RationLedger.Expenses[i].Cost <= left;
                if (paid[i]) left -= RationLedger.Expenses[i].Cost;
            }
            return paid;
        }

        private VisualElement BuildSlip()
        {
            VisualElement slip = Ui.Box(Ui.Paper, 36);
            slip.style.width = 620;
            slip.Add(Ui.Text($"배급표 정산서  /  {Flow.Session.CurrentDay.date}", 18, Ui.InkSoft, Ui.FontKind.Mono));
            DaySettlement s = _settlement;
            AddLine(slip, "이월", s.Carry);
            AddLine(slip, "기본 지급", s.Base);
            AddLine(slip, "처리 할당량 달성", s.QuotaBonus);
            if (Flow.Session.CurrentDay.HasDetainRequest) AddLine(slip, "상부 요청 이행", s.DetainBonus);
            if (s.MisjudgePenalty > 0) AddLine(slip, "오심 차감", -s.MisjudgePenalty, true);
            if (s.Bribe > 0) AddLine(slip, "출처 불명 봉투", s.Bribe);
            Label total = Ui.Text($"합계  {s.Total}장", 30, Ui.Ink, Ui.FontKind.SansBold);
            total.style.marginTop = 18;
            total.style.unityTextAlign = TextAnchor.MiddleRight;
            slip.Add(total);
            return slip;
        }

        private static void AddLine(VisualElement parent, string label, int value, bool red = false)
        {
            VisualElement row = Ui.Row();
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.paddingTop = 10;
            row.style.paddingBottom = 10;
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = Ui.PaperDim;
            row.Add(Ui.Text(label, 22, Ui.Ink, Ui.FontKind.Serif));
            string sign = value > 0 ? "+" : string.Empty;
            row.Add(Ui.Text($"{sign}{value}", 22, red ? Ui.Red : Ui.Ink, Ui.FontKind.Mono));
            parent.Add(row);
        }

        private void BuildDecision()
        {
            VisualElement box = Section("오늘 쓸 곳 (필요 8장)");
            for (int i = 0; i < RationLedger.Expenses.Length; i++) box.Add(ExpenseRow(i));
            _remain = Ui.Text(string.Empty, 22, Ui.Fg, Ui.FontKind.Mono);
            _remain.style.marginTop = 16;
            box.Add(_remain);
            _right.Add(box);
            Label go = Ui.Button("귀가", Close, 26, true);
            go.style.marginTop = 24;
            go.style.alignSelf = Align.FlexEnd;
            _right.Add(go);
            RefreshExpenses();
        }

        private VisualElement ExpenseRow(int i)
        {
            ExpenseItem e = RationLedger.Expenses[i];
            VisualElement row = Ui.Row();
            row.style.justifyContent = Justify.SpaceBetween;
            Ui.Pad(row, 14);
            row.style.marginBottom = 8;
            row.Add(Ui.Text(e.Name, 24, Ui.Fg));
            row.Add(Ui.Text($"{e.Cost}장", 22, Ui.FgDim, Ui.FontKind.Mono));
            Ui.OnClick(row, () => Toggle(i, row));
            _expenseRows.Add(row);
            return row;
        }

        private void Toggle(int i, VisualElement row)
        {
            if (_closed) return;
            bool next = !_paid[i];
            _paid[i] = next;
            if (next && RationLedger.CostOf(_paid) > _settlement.Total)
            {
                _paid[i] = false;
                Sfx.Play(SfxId.Error);
                Anim.Shake(row);
                return;
            }
            Sfx.Play(SfxId.Click);
            RefreshExpenses();
        }

        private void RefreshExpenses()
        {
            for (int i = 0; i < _expenseRows.Count; i++)
            {
                VisualElement r = _expenseRows[i];
                r.style.backgroundColor = _paid[i] ? Ui.Hex("#34322e") : Color.clear;
                Ui.Border(r, 2, _paid[i] ? Ui.Paper : Ui.PanelLine);
                r.style.opacity = _paid[i] ? 1f : 0.55f;
            }
            int left = _settlement.Total - RationLedger.CostOf(_paid);
            _remain.text = $"남는 배급표 {left}장 (다음 날로 이월)";
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            Flow.Session.CloseDay(_settlement, _paid, out List<string> lines);
            Sfx.Play(SfxId.Stamp);
            _right.Clear();
            BuildFamilyResult(lines);
        }

        private void BuildFamilyResult(List<string> lines)
        {
            VisualElement box = Section("그날 밤");
            if (lines.Count == 0) box.Add(Ui.Text("모두가 따뜻하게 잤다.", 22, Ui.Fg, Ui.FontKind.Serif));
            foreach (string l in lines)
            {
                Label t = Ui.Text(l, 22, Ui.Fg, Ui.FontKind.Serif);
                t.style.marginBottom = 8;
                box.Add(t);
            }
            _right.Add(box);
            var photo = new FamilyPhoto(Flow.Session.State.Family);
            photo.style.marginTop = 24;
            _right.Add(photo);
            string next = Flow.Session.HasNextDay ? "다음 날" : "기록 정리";
            Label go = Ui.Button(next, Flow.NextDay, 26, true);
            go.style.marginTop = 24;
            go.style.alignSelf = Align.FlexEnd;
            _right.Add(go);
            Anim.SlideIn(box, 20f, 0.4f);
        }
    }
}
