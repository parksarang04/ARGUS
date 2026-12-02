using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>도장 찍힘, 토스트 메시지 같은 일회성 연출.</summary>
    public static class StampFx
    {
        /// <summary>부모 요소 위에 도장을 쾅 찍는다. 찍힌 도장은 남는다.</summary>
        public static VisualElement Stamp(VisualElement parent, string text, Color color, float angle, float size = 64)
        {
            if (parent == null) return null;
            Label s = Ui.Text(text, (int)size, color, Ui.FontKind.SansBold);
            s.pickingMode = PickingMode.Ignore;
            s.style.position = Position.Absolute;
            s.style.alignSelf = Align.Center;
            s.style.top = Length.Percent(38);
            s.style.left = Length.Percent(12);
            s.style.right = Length.Percent(12);
            s.style.unityTextAlign = TextAnchor.MiddleCenter;
            Ui.Border(s, 6, color);
            Ui.Pad(s, 10);
            s.style.rotate = new Rotate(Angle.Degrees(angle));
            s.style.letterSpacing = 8;
            parent.Add(s);
            Anim.Slam(s, 0.18f);
            return s;
        }

        /// <summary>화면 하단에 잠깐 떴다 사라지는 한 줄 메시지.</summary>
        public static void Toast(VisualElement root, string text, Color accent, float seconds = 2.6f)
        {
            if (root == null) return;
            VisualElement box = Ui.Box(Ui.Hex("#0d0d0d"), 18);
            box.pickingMode = PickingMode.Ignore;
            box.style.position = Position.Absolute;
            box.style.left = Length.Percent(25);
            box.style.right = Length.Percent(25);
            box.style.bottom = 150;
            box.style.borderLeftWidth = 6;
            box.style.borderLeftColor = accent;
            Label l = Ui.Text(text, 22, Ui.Fg);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            box.Add(l);
            root.Add(box);
            Anim.SlideIn(box, 20f, 0.25f);
            Anim.Delay(box, seconds, () => Anim.Fade(box, 1f, 0f, 0.4f, box.RemoveFromHierarchy));
        }
    }
}
