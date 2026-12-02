using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI
{
    /// <summary>색, 글꼴, 요소 생성 도우미. 붉은색은 도장/필름/REC/붉은 실에만 쓴다 (GDD D.1).</summary>
    public static class Ui
    {
        public static readonly Color Bg = Hex("#151515");
        public static readonly Color Panel = Hex("#222222");
        public static readonly Color PanelLine = Hex("#3a3a3a");
        public static readonly Color Paper = Hex("#dcd6c8");
        public static readonly Color PaperDim = Hex("#bfb8a8");
        public static readonly Color Ink = Hex("#1b1a18");
        public static readonly Color InkSoft = Hex("#5a564e");
        public static readonly Color Fg = Hex("#e6e3dc");
        public static readonly Color FgDim = Hex("#8f8b84");
        public static readonly Color Red = Hex("#c4261d");
        public static readonly Color Select = Hex("#f2efe6");

        public enum FontKind { Sans, SansBold, Serif, Mono }

        private static Font _sans, _bold, _serif, _mono;

        public static void LoadFonts()
        {
            _sans = LoadFont("Fonts/ArgusSans");
            _bold = LoadFont("Fonts/ArgusSansBold");
            _serif = LoadFont("Fonts/ArgusSerif");
            _mono = LoadFont("Fonts/ArgusMono");
        }

        private static Font LoadFont(string path)
        {
            Font f = Resources.Load<Font>(path);
            if (f == null) Debug.LogWarning($"[ARGUS] 글꼴 없음: Resources/{path}");
            return f;
        }

        public static void SetFont(VisualElement e, FontKind kind)
        {
            Font f = kind switch
            {
                FontKind.SansBold => _bold,
                FontKind.Serif => _serif,
                FontKind.Mono => _mono,
                _ => _sans
            };
            if (f != null) e.style.unityFontDefinition = FontDefinition.FromFont(f);
        }

        public static Label Text(string text, int size, Color color, FontKind font = FontKind.Sans)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = color;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = 0;
            l.style.marginRight = 0;
            l.style.paddingLeft = 0;
            l.style.paddingRight = 0;
            SetFont(l, font);
            return l;
        }

        public static VisualElement Box(Color bg, float pad = 0)
        {
            var v = new VisualElement();
            v.style.backgroundColor = bg;
            Pad(v, pad);
            return v;
        }

        public static VisualElement Row()
        {
            var v = new VisualElement();
            v.style.flexDirection = FlexDirection.Row;
            v.style.alignItems = Align.Center;
            return v;
        }

        public static VisualElement Column()
        {
            var v = new VisualElement();
            v.style.flexDirection = FlexDirection.Column;
            return v;
        }

        public static void Pad(VisualElement v, float p)
        {
            v.style.paddingLeft = p;
            v.style.paddingRight = p;
            v.style.paddingTop = p;
            v.style.paddingBottom = p;
        }

        public static void Border(VisualElement v, float w, Color c)
        {
            v.style.borderLeftWidth = w;
            v.style.borderRightWidth = w;
            v.style.borderTopWidth = w;
            v.style.borderBottomWidth = w;
            v.style.borderLeftColor = c;
            v.style.borderRightColor = c;
            v.style.borderTopColor = c;
            v.style.borderBottomColor = c;
        }

        public static void Radius(VisualElement v, float r)
        {
            v.style.borderTopLeftRadius = r;
            v.style.borderTopRightRadius = r;
            v.style.borderBottomLeftRadius = r;
            v.style.borderBottomRightRadius = r;
        }

        public static void Fill(VisualElement v)
        {
            v.style.position = Position.Absolute;
            v.style.left = 0;
            v.style.right = 0;
            v.style.top = 0;
            v.style.bottom = 0;
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        /// <summary>클릭 가능한 라벨 버튼 (테마 의존 없이 직접 그린다).</summary>
        public static Label Button(string text, Action onClick, int size = 22, bool primary = false)
        {
            Label b = Text(text, size, primary ? Bg : Fg, FontKind.SansBold);
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.style.backgroundColor = primary ? Paper : Panel;
            Border(b, 2, primary ? Paper : PanelLine);
            b.style.paddingLeft = 28;
            b.style.paddingRight = 28;
            b.style.paddingTop = 12;
            b.style.paddingBottom = 12;
            Hover(b, primary ? Select : Hex("#2e2e2e"), primary ? Paper : Panel);
            OnClick(b, onClick);
            return b;
        }

        /// <summary>
        /// 클릭 처리. ClickEvent 대신 Clickable 매니퓰레이터를 써서 포인터 캡처까지 처리한다
        /// (빠른 연속 클릭에서 클릭이 누락되는 문제 방지).
        /// </summary>
        public static void OnClick(VisualElement e, Action onClick)
        {
            if (e == null) return;
            e.AddManipulator(new Clickable(() => SafeInvoke(onClick)));
        }

        public static void Hover(VisualElement e, Color over, Color normal)
        {
            e.RegisterCallback<PointerEnterEvent>(_ => { if (e.enabledSelf) e.style.backgroundColor = over; });
            e.RegisterCallback<PointerLeaveEvent>(_ => e.style.backgroundColor = normal);
        }

        public static void SafeInvoke(Action a)
        {
            try
            {
                a?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
