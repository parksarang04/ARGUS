using System;
using Argus.Audio;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>
    /// 메인 시작화면. 인트로의 취조실 컷을 배경으로 천천히 밀고, CRT 질감과 REC 램프를 얹는다.
    /// 메뉴: 새 심사 시작 / 이어하기(준비 중) / 인트로 다시 보기 / 종료.
    /// </summary>
    public class TitleScreen : ScreenBase
    {
        private const float DriftSeconds = 40f;

        public TitleScreen(GameFlow flow) : base(flow) { }

        public override void Build()
        {
            Root.style.backgroundColor = Color.black;
            Root.style.overflow = Overflow.Hidden;
            Root.Add(Background());
            Root.Add(Shade());
            Root.Add(new CrtOverlay(0.05f, 0.14f));
            Root.Add(RecLamp());
            Root.Add(Menu());
            Root.Add(Footer());
        }

        private VisualElement Background()
        {
            var bg = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(bg);
            Texture2D tex = Resources.Load<Texture2D>("UI/title_bg");
            if (tex != null) bg.style.backgroundImage = new StyleBackground(tex);
            bg.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            Drift(bg, true);
            return bg;
        }

        private static void Drift(VisualElement bg, bool zoomIn)
        {
            float from = zoomIn ? 1.02f : 1.12f, to = zoomIn ? 1.12f : 1.02f;
            Anim.Run(bg, DriftSeconds, t =>
            {
                float s = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                bg.style.scale = new Scale(new Vector3(s, s, 1f));
            }, () => Drift(bg, !zoomIn));
        }

        private static VisualElement Shade()
        {
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(shade);
            shade.generateVisualContent += ctx =>
            {
                Rect r = ctx.visualElement.contentRect;
                Painter2D p = ctx.painter2D;
                p.fillColor = Ui.WithAlpha(Color.black, 0.78f);
                p.BeginPath();
                p.MoveTo(new Vector2(0, 0));
                p.LineTo(new Vector2(r.width * 0.42f, 0));
                p.LineTo(new Vector2(r.width * 0.30f, r.height));
                p.LineTo(new Vector2(0, r.height));
                p.ClosePath();
                p.Fill();
            };
            return shade;
        }

        private static VisualElement RecLamp()
        {
            VisualElement row = Ui.Row();
            row.pickingMode = PickingMode.Ignore;
            row.style.position = Position.Absolute;
            row.style.right = 56;
            row.style.top = 44;
            var dot = new VisualElement();
            dot.style.width = 16;
            dot.style.height = 16;
            Ui.Radius(dot, 8);
            dot.style.backgroundColor = Ui.Red;
            row.Add(dot);
            Label clock = Ui.Text("REC  84.11.15  02:13:00", 20, Ui.Fg, Ui.FontKind.Mono);
            clock.style.marginLeft = 10;
            row.Add(clock);
            int sec = 0;
            row.schedule.Execute(() =>
            {
                sec++;
                dot.style.opacity = sec % 2 == 0 ? 1f : 0.2f;
                clock.text = $"REC  84.11.15  02:{13 + sec / 60:00}:{sec % 60:00}";
            }).Every(1000);
            return row;
        }

        private VisualElement Menu()
        {
            VisualElement col = Ui.Column();
            col.style.position = Position.Absolute;
            col.style.left = 120;
            col.style.top = Length.Percent(24);
            Label title = Ui.Text("ARGUS", 150, Ui.Fg, Ui.FontKind.SansBold);
            title.style.letterSpacing = 30;
            col.Add(title);
            var line = new VisualElement();
            line.style.width = 420;
            line.style.height = 5;
            line.style.backgroundColor = Ui.Red;
            line.style.marginBottom = 16;
            col.Add(line);
            Label sub = Ui.Text("STATE INTERROGATION BUREAU  -  1984", 20, Ui.FgDim, Ui.FontKind.Mono);
            sub.style.letterSpacing = 4;
            sub.style.marginBottom = 64;
            col.Add(sub);
            AddItems(col);
            Anim.SlideIn(col, 30f, 0.8f);
            return col;
        }

        private void AddItems(VisualElement col)
        {
            col.Add(Item("새 심사 시작", () => { Sfx.Play(SfxId.Stamp); Flow.NewGame(); }, true));
            col.Add(Item("이어하기  (준비 중)", null, false));
            bool hasIntro = IntroVideoScreen.Exists();
            col.Add(Item("인트로 다시 보기", hasIntro ? (Action)Flow.PlayIntro : null, hasIntro));
            col.Add(Item("종료", Quit, true));
        }

        private static VisualElement Item(string text, Action onClick, bool enabled)
        {
            VisualElement row = Ui.Row();
            row.style.height = 58;
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.width = 6;
            bar.style.height = 30;
            bar.style.marginRight = 18;
            bar.style.backgroundColor = Color.clear;
            row.Add(bar);
            Label l = Ui.Text(text, 30, enabled ? Ui.Fg : Ui.FgDim, Ui.FontKind.SansBold);
            l.pickingMode = PickingMode.Ignore;
            row.Add(l);
            if (!enabled)
            {
                row.style.opacity = 0.45f;
                return row;
            }
            row.RegisterCallback<PointerEnterEvent>(_ => HoverItem(row, bar, true));
            row.RegisterCallback<PointerLeaveEvent>(_ => HoverItem(row, bar, false));
            Ui.OnClick(row, onClick);
            return row;
        }

        private static void HoverItem(VisualElement row, VisualElement bar, bool on)
        {
            bar.style.backgroundColor = on ? Ui.Fg : Color.clear;
            row.style.translate = new Translate(on ? 12 : 0, 0);
            if (on) Sfx.Play(SfxId.Click, 0.35f);
        }

        private static VisualElement Footer()
        {
            Label f = Ui.Text("1장 「문지기들」  /  수직 슬라이스 v0.2", 18, Ui.FgDim, Ui.FontKind.Mono);
            f.pickingMode = PickingMode.Ignore;
            f.style.position = Position.Absolute;
            f.style.left = 120;
            f.style.bottom = 48;
            return f;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
