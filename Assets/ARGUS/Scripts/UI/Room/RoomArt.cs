using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Room
{
    /// <summary>
    /// 그림으로 그린 취조실 (Resources/Room). 배경 한 장 + 인물 앞을 가리는 테이블 앞면 +
    /// 테이블 위 소품 + 빛 기둥 속 먼지 + 전등 깜빡임. 기준 해상도 1920x1080.
    /// 배경 그림이 없으면 Available 이 false 이고, 호출하는 쪽이 RoomLayers(코드로 그린 방)를 쓴다.
    /// </summary>
    public static class RoomArt
    {
        /// <summary>배경 그림에서 테이블 윗면이 시작되는 높이. 이 아래는 인물 앞을 가린다.</summary>
        public const float TableTop = 884f;
        public const float LampX = 958f, LampBottom = 282f;

        private static Texture2D _bg;

        public static bool Available => Background != null;

        public static Texture2D Background => _bg != null ? _bg : _bg = Resources.Load<Texture2D>("Room/room_bg");

        public static Texture2D Tex(string name)
        {
            Texture2D t = Resources.Load<Texture2D>($"Room/{name}");
            if (t == null) Debug.LogWarning($"[ARGUS] 방 그림 없음: Resources/Room/{name}");
            return t;
        }

        public static VisualElement Backdrop() => Plate(0f);

        /// <summary>테이블 앞면만 잘라 낸 층. 인물 위에 얹어 인물 하반신을 테이블 뒤로 숨긴다.</summary>
        public static VisualElement TableFront() => Plate(TableTop);

        private static VisualElement Plate(float top)
        {
            var win = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(win);
            win.style.top = top;
            win.style.overflow = Overflow.Hidden;
            var img = new VisualElement { pickingMode = PickingMode.Ignore };
            img.style.position = Position.Absolute;
            img.style.left = 0;
            img.style.top = -top;
            img.style.width = 1920;
            img.style.height = 1080;
            img.style.backgroundImage = new StyleBackground(Background);
            img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            win.Add(img);
            return win;
        }

        /// <summary>테이블 위 소품 그림 (배경 투명 PNG).</summary>
        public static VisualElement Prop(string name, float left, float top, float width, float degrees)
        {
            Texture2D t = Tex(name);
            var p = new VisualElement { pickingMode = PickingMode.Ignore };
            p.style.position = Position.Absolute;
            p.style.left = left;
            p.style.top = top;
            p.style.width = width;
            p.style.height = t != null ? width * t.height / t.width : width;
            if (t != null) p.style.backgroundImage = new StyleBackground(t);
            p.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            p.style.rotate = new Rotate(Angle.Degrees(degrees));
            return p;
        }

        /// <summary>전등이 아주 가끔 짧게 꺼졌다 켜진다 (방 전체가 잠깐 어두워짐).</summary>
        public static VisualElement Flicker()
        {
            var dark = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(dark);
            dark.style.backgroundColor = Color.black;
            dark.style.opacity = 0f;
            var rng = new System.Random();
            dark.schedule.Execute(() =>
            {
                try
                {
                    if (rng.NextDouble() > 0.03) return;
                    dark.style.opacity = 0.35f;
                    dark.schedule.Execute(() => dark.style.opacity = 0f).StartingIn(60 + rng.Next(80));
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }).Every(200);
            return dark;
        }

        public static VisualElement Dust() => new DustMotes(LampX, LampBottom, TableTop);
    }
}
