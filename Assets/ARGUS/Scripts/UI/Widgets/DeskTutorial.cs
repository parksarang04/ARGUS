using Argus.UI.Room;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 첫 심사용 안내. 글 설명 대신 지금 눌러야 할 곳에 테두리를 깜빡이고 한 줄만 띄운다.
    /// 안내 한 줄은 노란 포스트잇에 적는다. 클릭을 막지 않는다.
    /// </summary>
    public class DeskTutorial : VisualElement
    {
        private const float Pad = 8f;
        private readonly VisualElement _frame;
        private readonly VisualElement _tip;
        private readonly Label _tipText;
        private VisualElement _target;
        private bool _tipAbove;
        private Vector2? _tipAt;

        public DeskTutorial()
        {
            pickingMode = PickingMode.Ignore;
            Ui.Fill(this);
            _frame = new VisualElement { pickingMode = PickingMode.Ignore };
            _frame.style.position = Position.Absolute;
            Ui.Border(_frame, 4, Ui.Select);
            Add(_frame);
            _tip = Ui.Box(Ui.Select, 16);
            _tip.pickingMode = PickingMode.Ignore;
            RoomStyle.Sticky(_tip);
            _tip.Add(Tape());
            _tip.style.position = Position.Absolute;
            _tipText = Ui.Text(string.Empty, 22, Ui.Ink, Ui.FontKind.SansBold);
            _tipText.pickingMode = PickingMode.Ignore;
            _tip.Add(_tipText);
            Add(_tip);
            style.display = DisplayStyle.None;
            schedule.Execute(Follow).Every(80);
            schedule.Execute(Pulse).Every(450);
        }

        /// <summary>포스트잇 위에 붙인 반투명 테이프 조각.</summary>
        private static VisualElement Tape()
        {
            var t = new VisualElement { pickingMode = PickingMode.Ignore };
            t.style.position = Position.Absolute;
            t.style.left = Length.Percent(35);
            t.style.top = -10;
            t.style.width = 70;
            t.style.height = 20;
            t.style.backgroundColor = Ui.WithAlpha(Ui.Hex("#f1eee2"), 0.55f);
            t.style.rotate = new Rotate(Angle.Degrees(3f));
            return t;
        }

        public void Point(VisualElement target, string text, bool tipAbove = false)
        {
            _target = target;
            _tipAbove = tipAbove;
            _tipAt = null;
            _tipText.text = text;
            style.display = target == null ? DisplayStyle.None : DisplayStyle.Flex;
            Follow();
            if (target != null) Anim.SlideIn(_tip, tipAbove ? 10f : -10f, 0.25f);
        }

        public void Hide() => Point(null, string.Empty);

        /// <summary>테두리는 target 에, 포스트잇은 화면의 고정 위치(at)에 붙인다 (대사와 겹치지 않게).</summary>
        public void PointAt(VisualElement target, string text, Vector2 at)
        {
            Point(target, text);
            _tipAt = at;
            Follow();
        }

        private void Pulse()
        {
            _frame.style.opacity = _frame.resolvedStyle.opacity > 0.6f ? 0.35f : 1f;
        }

        private void Follow()
        {
            if (_target == null || _target.panel == null) return;
            Rect wb = _target.worldBound;
            if (float.IsNaN(wb.width) || wb.width < 1f) return;
            Vector2 tl = this.WorldToLocal(wb.position);
            _frame.style.left = tl.x - Pad;
            _frame.style.top = tl.y - Pad;
            _frame.style.width = wb.width + Pad * 2;
            _frame.style.height = wb.height + Pad * 2;
            if (_tipAt.HasValue)
            {
                _tip.style.left = _tipAt.Value.x;
                _tip.style.top = _tipAt.Value.y;
                return;
            }
            _tip.style.left = tl.x;
            float tipH = _tip.resolvedStyle.height;
            if (float.IsNaN(tipH)) tipH = 50f;
            _tip.style.top = _tipAbove ? tl.y - Pad - tipH - 10 : tl.y + wb.height + Pad + 10;
        }
    }
}
