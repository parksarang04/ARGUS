using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 화면 위에 덮는 CRT 질감 (스캔라인 + 필름 노이즈 + 비네트). 클릭을 막지 않는다.
    /// </summary>
    public class CrtOverlay : VisualElement
    {
        private const int NoiseFrames = 4;
        private const int NoiseSize = 256;
        private static Texture2D _scan;
        private static Texture2D[] _noise;
        private static Texture2D _vignette;

        private readonly VisualElement _grain;
        private int _frame;

        public CrtOverlay(float grainAlpha = 0.06f, float scanAlpha = 0.18f)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Fill(this);
            EnsureTextures();
            Add(Layer(_vignette, BackgroundSizeType.Cover, 1f));
            VisualElement scan = Layer(_scan, BackgroundSizeType.Length, scanAlpha);
            scan.style.backgroundSize = new BackgroundSize(new Length(4), new Length(4));
            scan.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            Add(scan);
            _grain = Layer(_noise[0], BackgroundSizeType.Length, grainAlpha);
            _grain.style.backgroundSize = new BackgroundSize(new Length(NoiseSize), new Length(NoiseSize));
            _grain.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            Add(_grain);
            schedule.Execute(StepGrain).Every(60);
        }

        private static VisualElement Layer(Texture2D tex, BackgroundSizeType size, float alpha)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(v);
            v.style.backgroundImage = new StyleBackground(tex);
            if (size != BackgroundSizeType.Length) v.style.backgroundSize = new BackgroundSize(size);
            v.style.opacity = alpha;
            return v;
        }

        private void StepGrain()
        {
            _frame = (_frame + 1) % NoiseFrames;
            _grain.style.backgroundImage = new StyleBackground(_noise[_frame]);
        }

        private static void EnsureTextures()
        {
            if (_scan != null) return;
            _scan = MakeScan();
            _noise = new Texture2D[NoiseFrames];
            for (int i = 0; i < NoiseFrames; i++) _noise[i] = MakeNoise(i);
            _vignette = MakeVignette(256);
        }

        private static Texture2D MakeScan()
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                t.SetPixel(x, y, y == 0 ? new Color(0, 0, 0, 1f) : new Color(0, 0, 0, 0f));
            t.Apply();
            return t;
        }

        private static Texture2D MakeNoise(int seed)
        {
            var t = new Texture2D(NoiseSize, NoiseSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var rng = new System.Random(seed * 7919 + 13);
            var px = new Color32[NoiseSize * NoiseSize];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)rng.Next(0, 256);
                px[i] = new Color32(v, v, v, 255);
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        private static Texture2D MakeVignette(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01((dx * dx + dy * dy - 0.35f) * 0.75f);
                t.SetPixel(x, y, new Color(0, 0, 0, a));
            }
            t.Apply();
            return t;
        }
    }
}
