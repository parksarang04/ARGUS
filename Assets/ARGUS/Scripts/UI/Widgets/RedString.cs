using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 고른 진술 줄과 고른 서류 항목을 잇는 빨간 실. 화면 전체를 덮는 투명 층에 그린다.
    /// 양 끝은 핀(작은 원)으로 표시하고, 실은 아래로 살짝 처진 곡선이다.
    /// </summary>
    public class RedString : VisualElement
    {
        private const float Sag = 70f;        // 실이 아래로 처지는 정도 (px)
        private const float Width = 3f;
        private const float PinRadius = 7f;

        private readonly Func<VisualElement> _from;
        private readonly Func<VisualElement> _to;
        private Vector2 _a, _b;
        private bool _visible;
        private float _drawIn;                // 0 -> 1, 실이 뻗어 나가는 애니메이션

        /// <param name="from">실이 시작되는 요소 (진술 줄). null 이면 실을 숨긴다.</param>
        /// <param name="to">실이 닿는 요소 (서류 항목). null 이면 실을 숨긴다.</param>
        public RedString(Func<VisualElement> from, Func<VisualElement> to)
        {
            _from = from;
            _to = to;
            pickingMode = PickingMode.Ignore;
            Ui.Fill(this);
            generateVisualContent += Draw;
            schedule.Execute(Tick).Every(33);
        }

        private void Tick()
        {
            try
            {
                VisualElement a = _from?.Invoke();
                VisualElement b = _to?.Invoke();
                bool show = a != null && b != null && a.panel != null && b.panel != null;
                if (!show)
                {
                    if (_visible) { _visible = false; _drawIn = 0f; MarkDirtyRepaint(); }
                    return;
                }
                _visible = true;
                _a = this.WorldToLocal(new Vector2(a.worldBound.xMin, a.worldBound.center.y));
                _b = this.WorldToLocal(new Vector2(b.worldBound.xMax, b.worldBound.center.y));
                _drawIn = Mathf.Min(1f, _drawIn + 0.12f);
                MarkDirtyRepaint();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void Draw(MeshGenerationContext ctx)
        {
            if (!_visible) return;
            Painter2D p = ctx.painter2D;
            Vector2 mid = (_a + _b) * 0.5f + new Vector2(0f, Sag);
            Vector2 end = Point(_a, mid, _b, Anim.EaseOut(_drawIn));
            p.strokeColor = Ui.WithAlpha(Ui.Red, 0.9f);
            p.lineWidth = Width;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(_a);
            int steps = Mathf.Max(2, Mathf.RoundToInt(24 * _drawIn));
            for (int i = 1; i <= steps; i++)
            {
                p.LineTo(Point(_a, mid, _b, _drawIn * i / steps));
            }
            p.Stroke();
            Pin(p, _a);
            if (_drawIn >= 1f) Pin(p, end);
        }

        private static Vector2 Point(Vector2 a, Vector2 m, Vector2 b, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * m + t * t * b;
        }

        private static void Pin(Painter2D p, Vector2 at)
        {
            p.fillColor = Ui.Hex("#8f1a14");
            p.BeginPath();
            p.Arc(at, PinRadius, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
            p.fillColor = Ui.WithAlpha(Color.white, 0.5f);
            p.BeginPath();
            p.Arc(at + new Vector2(-2f, -2f), PinRadius * 0.3f, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }
    }
}
