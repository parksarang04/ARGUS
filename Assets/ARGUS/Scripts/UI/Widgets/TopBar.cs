using Argus.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 상단바: 일차와 날짜, 처리 수, 상부 신임, 배급표 (GDD D.3 - 수치는 이 네 개만 보인다).
    /// </summary>
    public class TopBar : VisualElement
    {
        private readonly GameSession _session;
        private readonly Label _day;
        private readonly Label _processed;
        private readonly Label _trust;
        private readonly Label _ration;

        public TopBar(GameSession session)
        {
            _session = session;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = 64;
            style.paddingLeft = 32;
            style.paddingRight = 32;
            style.backgroundColor = Ui.Hex("#0e0e0e");
            style.borderBottomWidth = 1;
            style.borderBottomColor = Ui.PanelLine;

            Label brand = Ui.Text("ARGUS  /  카르넬 국가안전부 심사과", 18, Ui.FgDim, Ui.FontKind.Mono);
            brand.style.flexGrow = 1;
            Add(brand);
            _day = Chip(this);
            _processed = Chip(this);
            _trust = Chip(this);
            _ration = Chip(this);

            _session.StateChanged += Refresh;
            RegisterCallback<DetachFromPanelEvent>(_ => _session.StateChanged -= Refresh);
            Refresh();
        }

        private static Label Chip(VisualElement parent)
        {
            Label l = Ui.Text(string.Empty, 20, Ui.Fg, Ui.FontKind.Mono);
            l.style.marginLeft = 36;
            parent.Add(l);
            return l;
        }

        public void Refresh()
        {
            try
            {
                GameState s = _session.State;
                var day = _session.CurrentDay;
                _day.text = $"{day.day}일차  {day.date}";
                _processed.text = $"처리 {s.Today.Processed}/{day.quota}";
                _trust.text = $"상부 신임 {s.Trust}/{GameState.TrustMax}";
                _ration.text = $"배급표 {_session.ProjectedRations()}장";
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
