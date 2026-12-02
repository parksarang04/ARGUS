using System;
using Argus.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Room
{
    /// <summary>
    /// 화면 연출 층 (카메라 위, HUD 아래): 시네마 바(레터박스), 붉은 섬광 + [이의!] 도장, 테두리 어둡게(침묵 압박),
    /// 처분 후 암전 컷. 클릭은 막지 않는다 (컷 중에는 막는다).
    /// </summary>
    public class Cinematics : VisualElement
    {
        private const float BarHeight = 96f;

        private readonly VisualElement _top, _bottom, _flash, _vignette, _cut;
        private readonly Label _cutText, _slam;

        public Cinematics()
        {
            pickingMode = PickingMode.Ignore;
            Ui.Fill(this);
            _vignette = Layer(Color.clear);
            _vignette.generateVisualContent += DrawVignette;
            _vignette.style.opacity = 0f;
            _top = Bar(true);
            _bottom = Bar(false);
            _flash = Layer(Ui.WithAlpha(Ui.Red, 0.55f));
            _flash.style.opacity = 0f;
            _slam = SlamLabel();
            _cut = CutLayer(out _cutText);
            Add(_vignette);
            Add(_top);
            Add(_bottom);
            Add(_flash);
            Add(_slam);
            Add(_cut);
        }

        private static VisualElement Layer(Color c)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(v);
            v.style.backgroundColor = c;
            return v;
        }

        private static Label SlamLabel()
        {
            Label l = Ui.Text("이의!", 200, Ui.Red, Ui.FontKind.SansBold);
            l.pickingMode = PickingMode.Ignore;
            l.style.position = Position.Absolute;
            l.style.alignSelf = Align.Center;
            l.style.top = 330;
            l.style.rotate = new Rotate(Angle.Degrees(-8f));
            l.style.textShadow = new TextShadow { offset = new Vector2(6, 6), blurRadius = 0, color = Color.black };
            l.style.display = DisplayStyle.None;
            return l;
        }

        private static VisualElement CutLayer(out Label text)
        {
            VisualElement c = Layer(Color.black);
            c.style.alignItems = Align.Center;
            c.style.justifyContent = Justify.Center;
            c.style.display = DisplayStyle.None;
            text = Ui.Text(string.Empty, 40, Ui.Fg, Ui.FontKind.Serif);
            text.pickingMode = PickingMode.Ignore;
            c.Add(text);
            return c;
        }

        private static VisualElement Bar(bool top)
        {
            var b = new VisualElement { pickingMode = PickingMode.Ignore };
            b.style.position = Position.Absolute;
            b.style.left = 0;
            b.style.right = 0;
            b.style.height = BarHeight;
            if (top) b.style.top = 0; else b.style.bottom = 0;
            b.style.backgroundColor = Color.black;
            b.style.translate = new Translate(0, top ? -BarHeight : BarHeight);
            return b;
        }

        /// <summary>대사 중에는 시네마 바를 내리고, 조작할 때는 걷는다.</summary>
        public void Bars(bool on)
        {
            float from = on ? 1f : 0f, to = on ? 0f : 1f;
            Anim.Run(this, 0.35f, t =>
            {
                float k = Mathf.Lerp(from, to, Anim.EaseOut(t));
                _top.style.translate = new Translate(0, -BarHeight * k);
                _bottom.style.translate = new Translate(0, BarHeight * k);
            });
        }

        /// <summary>[이의] 성공: 붉은 섬광 + 큰 글씨 도장 + 쿵.</summary>
        public void Objection(Action done)
        {
            Ambient.Shot("boom", 0.9f);
            _flash.style.opacity = 1f;
            Anim.Fade(_flash, 1f, 0f, 0.6f);
            _slam.style.display = DisplayStyle.Flex;
            Anim.Slam(_slam, 0.18f);
            Anim.Delay(this, 1.1f, () =>
            {
                Anim.Fade(_slam, 1f, 0f, 0.25f, () => _slam.style.display = DisplayStyle.None);
                Ui.SafeInvoke(done);
            });
        }

        /// <summary>틀린 [이의]: 짧은 붉은 깜빡임만.</summary>
        public void Miss()
        {
            _flash.style.opacity = 0.35f;
            Anim.Fade(_flash, 0.35f, 0f, 0.3f);
        }

        /// <summary>침묵 압박, 녹음기 끈 동안: 화면 가장자리가 어두워진다.</summary>
        public void Vignette(bool on) => Anim.Fade(_vignette, _vignette.resolvedStyle.opacity, on ? 1f : 0f, 0.6f);

        private static void DrawVignette(MeshGenerationContext ctx)
        {
            Rect r = ctx.visualElement.contentRect;
            Painter2D p = ctx.painter2D;
            for (int i = 0; i < 10; i++)
            {
                float inset = i * 26f;
                p.strokeColor = new Color(0f, 0f, 0f, 0.12f);
                p.lineWidth = 52f;
                p.BeginPath();
                p.MoveTo(new Vector2(inset, inset));
                p.LineTo(new Vector2(r.width - inset, inset));
                p.LineTo(new Vector2(r.width - inset, r.height - inset));
                p.LineTo(new Vector2(inset, r.height - inset));
                p.ClosePath();
                p.Stroke();
            }
        }

        /// <summary>처분 뒤 암전 컷: 검은 화면에 한 줄, 문 닫히는 소리. seconds 뒤 done.</summary>
        public void Cut(string line, float seconds, Action done)
        {
            _cut.pickingMode = PickingMode.Position;
            _cut.style.display = DisplayStyle.Flex;
            _cutText.text = line ?? string.Empty;
            _cutText.style.opacity = 0f;
            Anim.Fade(_cut, 0f, 1f, 0.5f);
            Anim.Delay(this, 0.7f, () =>
            {
                Ambient.Shot("door", 0.9f);
                Anim.Fade(_cutText, 0f, 1f, 0.6f);
            });
            Anim.Delay(this, seconds, () => Ui.SafeInvoke(done));
        }
    }
}
