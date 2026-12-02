using Argus.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 가족 사진 액자. 가족 상태를 글 없이 그림으로만 보여준다 (GDD D.6).
    /// </summary>
    public class FamilyPhoto : VisualElement
    {
        private readonly FamilyStage _stage;

        public FamilyPhoto(FamilyStage stage)
        {
            _stage = stage;
            style.width = 300;
            style.height = 220;
            style.backgroundColor = Ui.Hex("#e8e2d4");
            Ui.Pad(this, 12);
            var inner = new VisualElement();
            inner.style.flexGrow = 1;
            inner.style.backgroundColor = PhotoTone(stage);
            inner.generateVisualContent += Draw;
            Add(inner);
        }

        private static Color PhotoTone(FamilyStage s) => s switch
        {
            FamilyStage.Danger => Ui.Hex("#3d3b37"),
            FamilyStage.Uneasy => Ui.Hex("#6e6a62"),
            _ => Ui.Hex("#8e897f")
        };

        private void Draw(MeshGenerationContext ctx)
        {
            Rect r = ctx.visualElement.contentRect;
            if (r.width < 4f) return;
            Painter2D p = ctx.painter2D;
            float w = r.width, h = r.height;
            Color sil = Ui.Hex("#1c1b19");
            Figure(p, sil, w * 0.30f, h, h * 0.62f, 1f);
            Figure(p, sil, w * 0.70f, h, h * 0.58f, 1f);
            float childScale = _stage == FamilyStage.Stable ? 0.62f : 0.52f;
            float childX = _stage == FamilyStage.Danger ? w * 0.62f : w * 0.50f;
            Figure(p, sil, childX, h, h * 0.62f * childScale, 1f);
            if (_stage == FamilyStage.Danger) Crack(p, w, h);
        }

        private static void Figure(Painter2D p, Color c, float cx, float floor, float height, float alpha)
        {
            p.fillColor = Ui.WithAlpha(c, alpha);
            float head = height * 0.16f, sw = height * 0.26f;
            p.BeginPath();
            p.MoveTo(new Vector2(cx - sw, floor));
            p.LineTo(new Vector2(cx - sw * 0.8f, floor - height + head * 2f));
            p.LineTo(new Vector2(cx + sw * 0.8f, floor - height + head * 2f));
            p.LineTo(new Vector2(cx + sw, floor));
            p.ClosePath();
            p.Fill();
            p.BeginPath();
            p.Arc(new Vector2(cx, floor - height + head), head, Angle.Degrees(0f), Angle.Degrees(360f));
            p.Fill();
        }

        private static void Crack(Painter2D p, float w, float h)
        {
            p.strokeColor = Ui.Hex("#e8e2d4");
            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(w * 0.15f, 0));
            p.LineTo(new Vector2(w * 0.35f, h * 0.3f));
            p.LineTo(new Vector2(w * 0.28f, h * 0.55f));
            p.LineTo(new Vector2(w * 0.5f, h));
            p.Stroke();
        }
    }
}
