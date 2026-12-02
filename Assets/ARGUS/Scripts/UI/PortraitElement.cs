using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI
{
    /// <summary>
    /// 피의자 초상. Resources/Portraits/{id} 이미지가 있으면 그것을 쓰고,
    /// 없으면 얼굴 없는 각진 로우폴리 흉상을 코드로 그린다 (임시 아트).
    /// </summary>
    public class PortraitElement : VisualElement
    {
        private readonly int _seed;
        private readonly bool _hasImage;

        public PortraitElement(string suspectId)
        {
            _seed = string.IsNullOrEmpty(suspectId) ? 0 : suspectId.GetHashCode();
            style.backgroundColor = Ui.Hex("#2b2b2b");
            style.overflow = Overflow.Hidden;
            Texture2D tex = Resources.Load<Texture2D>($"Portraits/{suspectId}");
            _hasImage = tex != null;
            if (_hasImage)
            {
                style.backgroundImage = new StyleBackground(tex);
                style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            else
            {
                generateVisualContent += Draw;
            }
        }

        private float Rand(int salt, float min, float max)
        {
            var rng = new System.Random(_seed ^ (salt * 7919));
            return Mathf.Lerp(min, max, (float)rng.NextDouble());
        }

        private void Draw(MeshGenerationContext ctx)
        {
            Rect r = contentRect;
            if (r.width < 4f || r.height < 4f) return;
            Painter2D p = ctx.painter2D;
            float w = r.width, h = r.height;
            float cx = w * 0.5f + Rand(1, -0.03f, 0.03f) * w;
            DrawBackdrop(p, w, h);
            DrawShoulders(p, w, h, cx);
            DrawHead(p, w, h, cx);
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

        private static void DrawBackdrop(Painter2D p, float w, float h)
        {
            Poly(p, Ui.Hex("#333333"), new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, h * 0.55f), new Vector2(0, h * 0.75f));
            Poly(p, Ui.Hex("#262626"), new Vector2(0, h * 0.75f), new Vector2(w, h * 0.55f), new Vector2(w, h), new Vector2(0, h));
        }

        private void DrawShoulders(Painter2D p, float w, float h, float cx)
        {
            float top = h * 0.70f, sw = w * Rand(2, 0.40f, 0.48f);
            Color coat = Color.Lerp(Ui.Hex("#141414"), Ui.Hex("#4a4a4a"), Rand(3, 0f, 1f));
            Poly(p, coat, new Vector2(cx - sw * 0.45f, top), new Vector2(cx + sw * 0.45f, top),
                new Vector2(cx + sw, h * 0.86f), new Vector2(cx + sw * 1.1f, h), new Vector2(cx - sw * 1.1f, h),
                new Vector2(cx - sw, h * 0.86f));
            Poly(p, Ui.WithAlpha(Color.black, 0.35f), new Vector2(cx, top), new Vector2(cx + sw * 0.45f, top),
                new Vector2(cx + sw, h * 0.86f), new Vector2(cx + sw * 1.1f, h), new Vector2(cx, h));
            Poly(p, Ui.Hex("#d8d4cb"), new Vector2(cx - w * 0.07f, top - h * 0.01f), new Vector2(cx, h * 0.80f),
                new Vector2(cx + w * 0.07f, top - h * 0.01f), new Vector2(cx, top + h * 0.02f));
            Poly(p, Ui.Hex("#9c968c"), new Vector2(cx - w * 0.05f, h * 0.60f), new Vector2(cx + w * 0.05f, h * 0.60f),
                new Vector2(cx + w * 0.055f, top + h * 0.01f), new Vector2(cx - w * 0.055f, top + h * 0.01f));
        }

        private void DrawHead(Painter2D p, float w, float h, float cx)
        {
            float hw = w * Rand(4, 0.13f, 0.16f), top = h * 0.20f, chin = h * 0.63f;
            Color skin = Color.Lerp(Ui.Hex("#bdb7ac"), Ui.Hex("#e2ddd2"), Rand(5, 0f, 1f));
            Vector2 a = new Vector2(cx - hw, top + h * 0.07f), b = new Vector2(cx - hw * 0.6f, top);
            Vector2 c = new Vector2(cx + hw * 0.6f, top), d = new Vector2(cx + hw, top + h * 0.07f);
            Vector2 e = new Vector2(cx + hw * 0.92f, h * 0.48f), f = new Vector2(cx + hw * 0.35f, chin);
            Vector2 g = new Vector2(cx - hw * 0.35f, chin), k = new Vector2(cx - hw * 0.92f, h * 0.48f);
            Poly(p, skin, a, b, c, d, e, f, g, k);
            Poly(p, Ui.WithAlpha(Color.black, 0.28f), new Vector2(cx + hw * 0.1f, top), c, d, e, f, new Vector2(cx + hw * 0.1f, chin));
            Poly(p, Ui.Hex("#101010"), new Vector2(cx - hw * 0.95f, h * 0.33f), new Vector2(cx + hw * 0.95f, h * 0.33f),
                new Vector2(cx + hw * 0.9f, h * 0.39f), new Vector2(cx - hw * 0.9f, h * 0.39f));
            DrawHair(p, h, cx, hw, top);
        }

        private void DrawHair(Painter2D p, float h, float cx, float hw, float top)
        {
            Color hair = Color.Lerp(Ui.Hex("#0e0e0e"), Ui.Hex("#6b665e"), Rand(6, 0f, 1f));
            float fringe = h * Rand(7, 0.25f, 0.30f);
            Poly(p, hair, new Vector2(cx - hw * 1.08f, top + h * 0.09f), new Vector2(cx - hw * 0.65f, top - h * 0.03f),
                new Vector2(cx + hw * 0.65f, top - h * 0.03f), new Vector2(cx + hw * 1.08f, top + h * 0.09f),
                new Vector2(cx + hw * 0.95f, fringe), new Vector2(cx - hw * 0.2f, fringe - h * 0.03f),
                new Vector2(cx - hw * 0.98f, fringe + h * 0.04f));
        }
    }
}
