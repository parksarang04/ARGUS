using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Room
{
    /// <summary>
    /// 1인칭 취조실: 어두운 뒷벽, 천장에 매달린 전등 하나, 아래로 떨어지는 빛,
    /// 플레이어 앞에 놓인 테이블. 기준 해상도 1920x1080.
    /// </summary>
    public static class RoomLayers
    {
        public const float TableTop = 610f;
        private const float LampX = 960f, LampY = 92f;

        public static VisualElement Backdrop()
        {
            var root = Layer();
            root.style.backgroundImage = new StyleBackground(RoomTextures.Wall);
            root.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            root.generateVisualContent += DrawLamp;
            root.Add(Cone(0.22f));
            return root;
        }

        /// <summary>인물 앞을 지나는 옅은 빛 (먼지 낀 공기 느낌). 가끔 깜빡인다.</summary>
        public static VisualElement Haze()
        {
            VisualElement cone = Cone(0.28f);
            var rng = new System.Random();
            cone.schedule.Execute(() =>
            {
                if (rng.NextDouble() > 0.06) return;
                cone.style.opacity = 0.12f;
                cone.schedule.Execute(() => cone.style.opacity = 0.28f).StartingIn(70);
            }).Every(200);
            return cone;
        }

        public static VisualElement Table()
        {
            var t = Layer();
            t.generateVisualContent += DrawTable;
            var spot = new VisualElement { pickingMode = PickingMode.Ignore };
            spot.style.position = Position.Absolute;
            spot.style.left = 360;
            spot.style.top = TableTop - 60;
            spot.style.width = 1200;
            spot.style.height = 520;
            spot.style.backgroundImage = new StyleBackground(RoomTextures.Spot);
            spot.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            spot.style.opacity = 0.32f;
            t.Add(spot);
            return t;
        }

        private static VisualElement Layer()
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(v);
            return v;
        }

        private static VisualElement Cone(float alpha)
        {
            var c = new VisualElement { pickingMode = PickingMode.Ignore };
            c.style.position = Position.Absolute;
            c.style.left = LampX - 560;
            c.style.top = LampY + 30;
            c.style.width = 1120;
            c.style.height = TableTop - LampY + 140;
            c.style.backgroundImage = new StyleBackground(RoomTextures.Cone);
            c.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            c.style.opacity = alpha;
            return c;
        }

        private static void DrawLamp(MeshGenerationContext ctx)
        {
            Painter2D p = ctx.painter2D;
            p.strokeColor = Ui.Hex("#0b0b0b");
            p.lineWidth = 3f;
            p.BeginPath();
            p.MoveTo(new Vector2(LampX, 0));
            p.LineTo(new Vector2(LampX, LampY - 26));
            p.Stroke();
            Poly(p, Ui.Hex("#2a2a2a"), new Vector2(LampX - 22, LampY - 28), new Vector2(LampX + 22, LampY - 28),
                new Vector2(LampX + 70, LampY + 22), new Vector2(LampX - 70, LampY + 22));
            Poly(p, Ui.Hex("#151515"), new Vector2(LampX, LampY - 28), new Vector2(LampX + 22, LampY - 28),
                new Vector2(LampX + 70, LampY + 22), new Vector2(LampX, LampY + 22));
            Poly(p, Ui.Hex("#fff6dc"), new Vector2(LampX - 60, LampY + 22), new Vector2(LampX + 60, LampY + 22),
                new Vector2(LampX + 40, LampY + 32), new Vector2(LampX - 40, LampY + 32));
        }

        private static void DrawTable(MeshGenerationContext ctx)
        {
            Rect r = ctx.visualElement.contentRect;
            Painter2D p = ctx.painter2D;
            float w = r.width, h = r.height;
            Vector2 tl = new Vector2(w * 0.17f, TableTop), tr = new Vector2(w * 0.83f, TableTop);
            Vector2 br = new Vector2(w * 1.06f, h), bl = new Vector2(-w * 0.06f, h);
            Poly(p, Ui.Hex("#4a4741"), tl, tr, br, bl);
            Poly(p, Ui.Hex("#5b5850"), tl, tr, new Vector2(w * 0.86f, TableTop + 14), new Vector2(w * 0.14f, TableTop + 14));
            Poly(p, Ui.WithAlpha(Color.black, 0.35f), bl, new Vector2(w * 0.17f, TableTop + 14), tl);
            Poly(p, Ui.WithAlpha(Color.black, 0.35f), br, new Vector2(w * 0.83f, TableTop + 14), tr);
        }

        private static void Poly(Painter2D p, Color c, params Vector2[] pts)
        {
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.ClosePath();
            p.Fill();
        }
    }
}
