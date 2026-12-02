using UnityEngine;

namespace Argus.UI.Room
{
    /// <summary>취조실 조명용 그라데이션 텍스처를 코드로 만든다 (한 번만 생성해 재사용).</summary>
    public static class RoomTextures
    {
        private static Texture2D _cone, _spot, _wall;

        /// <summary>천장 전등에서 아래로 퍼지는 빛기둥. 위가 좁고 밝다.</summary>
        public static Texture2D Cone
        {
            get
            {
                if (_cone == null) _cone = MakeCone(256, 256);
                return _cone;
            }
        }

        /// <summary>테이블 위에 떨어지는 둥근 빛 자국.</summary>
        public static Texture2D Spot
        {
            get
            {
                if (_spot == null) _spot = MakeSpot(256);
                return _spot;
            }
        }

        /// <summary>뒷벽: 위는 거의 검고 가운데만 살짝 밝다.</summary>
        public static Texture2D Wall
        {
            get
            {
                if (_wall == null) _wall = MakeWall(128);
                return _wall;
            }
        }

        private static Texture2D New(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private static Texture2D MakeCone(int w, int h)
        {
            Texture2D t = New(w, h);
            for (int y = 0; y < h; y++)
            {
                float v = 1f - (float)y / (h - 1); // 텍스처 y=0 이 아래
                float half = Mathf.Lerp(0.08f, 0.5f, v);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((float)x / (w - 1) - 0.5f);
                    float edge = Mathf.Clamp01(1f - u / half);
                    float a = Mathf.Pow(edge, 1.6f) * Mathf.Lerp(0.9f, 0.25f, v);
                    t.SetPixel(x, y, new Color(1f, 0.97f, 0.9f, a));
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeSpot(int size)
        {
            Texture2D t = New(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                t.SetPixel(x, y, new Color(1f, 0.97f, 0.9f, a * a));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeWall(int size)
        {
            Texture2D t = New(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((float)x / (size - 1) - 0.5f) * 2f;
                float v = (float)y / (size - 1);
                float g = Mathf.Lerp(0.16f, 0.05f, u) * Mathf.Lerp(1f, 0.35f, v);
                t.SetPixel(x, y, new Color(g, g, g * 0.97f, 1f));
            }
            t.Apply();
            return t;
        }
    }
}
