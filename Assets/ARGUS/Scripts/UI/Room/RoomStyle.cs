using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Room
{
    /// <summary>
    /// 취조실 소품 재질: 누런 종이 + 클립, 결재 도장, 금속 명판(버튼/자막 테두리), 노란 포스트잇.
    /// 그림 파일이 없으면 원래 단색 스타일을 그대로 둔다.
    /// </summary>
    public static class RoomStyle
    {
        private const int MetalSlice = 16;

        /// <summary>종이 질감을 입히고, clip 이면 왼쪽 위에 클립을 끼운다.</summary>
        public static void Paper(VisualElement v, bool clip)
        {
            Texture2D t = Resources.Load<Texture2D>("Room/paper_tex");
            if (t != null)
            {
                v.style.backgroundImage = new StyleBackground(t);
                v.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            v.style.overflow = Overflow.Visible;
            Ui.Border(v, 1, Ui.WithAlpha(Color.black, 0.35f));
            if (clip) v.Add(Clip());
        }

        private static VisualElement Clip()
        {
            Texture2D t = Resources.Load<Texture2D>("Room/paper_clip");
            var c = new VisualElement { pickingMode = PickingMode.Ignore };
            c.style.position = Position.Absolute;
            c.style.left = 34;
            c.style.top = -34;
            c.style.width = 30;
            c.style.height = 75;
            c.style.rotate = new Rotate(Angle.Degrees(-8f));
            if (t != null) c.style.backgroundImage = new StyleBackground(t);
            return c;
        }

        /// <summary>붉은 잉크 "결재" 도장 (서류 머리 오른쪽 위).</summary>
        public static VisualElement ApprovalStamp()
        {
            VisualElement s = new VisualElement { pickingMode = PickingMode.Ignore };
            s.style.position = Position.Absolute;
            s.style.right = 22;
            s.style.top = 18;
            Ui.Border(s, 3, Ui.WithAlpha(Ui.Red, 0.75f));
            Ui.Radius(s, 4);
            s.style.paddingLeft = 8;
            s.style.paddingRight = 8;
            s.style.rotate = new Rotate(Angle.Degrees(-9f));
            Label l = Ui.Text("결 재", 18, Ui.WithAlpha(Ui.Red, 0.8f), Ui.FontKind.SansBold);
            l.pickingMode = PickingMode.Ignore;
            s.Add(l);
            return s;
        }

        /// <summary>금속 명판 재질 (네 귀퉁이 리벳). 9-slice 로 늘려도 귀퉁이가 안 찌그러진다.</summary>
        public static void Metal(VisualElement v)
        {
            Texture2D t = Resources.Load<Texture2D>("Room/metal_plate");
            if (t == null) return;
            v.style.backgroundImage = new StyleBackground(t);
            v.style.backgroundColor = Color.clear;
            v.style.unitySliceLeft = MetalSlice;
            v.style.unitySliceRight = MetalSlice;
            v.style.unitySliceTop = MetalSlice;
            v.style.unitySliceBottom = MetalSlice;
        }

        /// <summary>노란 포스트잇 재질 (튜토리얼 안내).</summary>
        public static void Sticky(VisualElement v)
        {
            Texture2D t = Resources.Load<Texture2D>("Room/sticky_tex");
            if (t != null) v.style.backgroundImage = new StyleBackground(t);
            else v.style.backgroundColor = Ui.Hex("#ecd670");
            v.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            v.style.rotate = new Rotate(Angle.Degrees(-2f));
            Ui.Border(v, 1, Ui.WithAlpha(Color.black, 0.25f));
        }
    }
}
