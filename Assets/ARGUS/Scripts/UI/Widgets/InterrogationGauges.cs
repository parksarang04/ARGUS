using System;
using System.Collections.Generic;
using Argus.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 심문 게이지 두 개: 피의자 평정심(막대, 60 이하 구간은 "흔들림"으로 붉게 표시)과
    /// 내 인내심(점 3개, 틀린 [이의]마다 하나씩 꺼짐). 라운드 표시도 함께.
    /// </summary>
    public class InterrogationGauges : VisualElement
    {
        private const float BarWidth = 320f;

        private readonly Interrogation _iq;
        private readonly VisualElement _fill;
        private readonly Label _round, _state;
        private readonly List<VisualElement> _pips = new List<VisualElement>();

        public InterrogationGauges(Interrogation iq)
        {
            _iq = iq ?? throw new ArgumentNullException(nameof(iq));
            pickingMode = PickingMode.Ignore;
            Add(Header(out _round));
            Add(Bar(out _fill));
            _state = Ui.Text(string.Empty, 15, Ui.FgDim, Ui.FontKind.Mono);
            _state.pickingMode = PickingMode.Ignore;
            _state.style.marginTop = 4;
            Add(_state);
            Add(Pips());
            _iq.Changed += Refresh;
            Refresh();
        }

        private static VisualElement Header(out Label round)
        {
            VisualElement row = Ui.Row();
            row.pickingMode = PickingMode.Ignore;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.width = BarWidth;
            Label t = Ui.Text("평정심", 16, Ui.Fg, Ui.FontKind.SansBold);
            t.pickingMode = PickingMode.Ignore;
            row.Add(t);
            round = Ui.Text(string.Empty, 15, Ui.FgDim, Ui.FontKind.Mono);
            round.pickingMode = PickingMode.Ignore;
            row.Add(round);
            return row;
        }

        private static VisualElement Bar(out VisualElement fill)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.width = BarWidth;
            bar.style.height = 14;
            bar.style.marginTop = 6;
            bar.style.backgroundColor = Ui.WithAlpha(Color.black, 0.6f);
            Ui.Border(bar, 1, Ui.FgDim);
            var mark = new VisualElement { pickingMode = PickingMode.Ignore };
            mark.style.position = Position.Absolute;
            mark.style.left = BarWidth * Interrogation.RevealThreshold / Interrogation.MaxComposure;
            mark.style.top = -4;
            mark.style.width = 2;
            mark.style.height = 22;
            mark.style.backgroundColor = Ui.FgDim;
            fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.height = Length.Percent(100);
            bar.Add(fill);
            bar.Add(mark);
            return bar;
        }

        private VisualElement Pips()
        {
            VisualElement row = Ui.Row();
            row.pickingMode = PickingMode.Ignore;
            row.style.marginTop = 10;
            row.style.alignItems = Align.Center;
            Label t = Ui.Text("인내심", 16, Ui.Fg, Ui.FontKind.SansBold);
            t.pickingMode = PickingMode.Ignore;
            t.style.marginRight = 12;
            row.Add(t);
            for (int i = 0; i < Interrogation.MaxPatience; i++)
            {
                var p = new VisualElement { pickingMode = PickingMode.Ignore };
                p.style.width = 16;
                p.style.height = 16;
                p.style.marginRight = 8;
                Ui.Radius(p, 8);
                Ui.Border(p, 2, Ui.Red);
                _pips.Add(p);
                row.Add(p);
            }
            return row;
        }

        private void Refresh()
        {
            float k = _iq.Composure / (float)Interrogation.MaxComposure;
            _fill.style.width = Length.Percent(k * 100f);
            bool shaken = _iq.Composure <= Interrogation.RevealThreshold;
            _fill.style.backgroundColor = shaken ? Ui.Red : Ui.Fg;
            _round.text = $"라운드 {_iq.Round + 1}/{_iq.RoundCount}";
            _state.text = _iq.Confessed ? "무너졌다" : _iq.ClammedUp ? "입을 닫았다" : shaken ? "흔들리는 중" : "버티는 중";
            for (int i = 0; i < _pips.Count; i++)
            {
                _pips[i].style.backgroundColor = i < _iq.Patience ? Ui.Red : Color.clear;
            }
        }
    }
}
