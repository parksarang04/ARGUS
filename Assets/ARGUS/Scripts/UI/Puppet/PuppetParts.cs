using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Puppet
{
    /// <summary>
    /// 초상 위에 얹는 움직이는 부품: 식은땀 방울만.
    /// (입/턱 움직임과 눈동자 반사광은 제거. 시선은 SuspectPuppet 의 고개 돌림, 감정은 자세와 신호로 표현)
    /// </summary>
    public class PuppetParts
    {
        private VisualElement _sweat;
        private bool _active;

        public static PuppetParts Fallback(VisualElement body, string id)
        {
            var p = new PortraitElement(id);
            Ui.Fill(p);
            p.style.backgroundColor = Color.clear;
            body.Add(p);
            return new PuppetParts();
        }

        public static PuppetParts Build(VisualElement body, Texture2D tex, RigData rig, float size)
        {
            var parts = new PuppetParts { _active = true };
            float k = size / RigData.ImageSize;
            body.Add(Image(tex, size));
            parts._sweat = Sweat(rig, k, size);
            body.Add(parts._sweat);
            return parts;
        }

        private static VisualElement Image(Texture2D tex, float size)
        {
            var img = new VisualElement { pickingMode = PickingMode.Ignore };
            img.style.position = Position.Absolute;
            img.style.width = size;
            img.style.height = size;
            img.style.backgroundImage = new StyleBackground(tex);
            img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            return img;
        }

        private static VisualElement Sweat(RigData rig, float k, float size)
        {
            float d = Mathf.Max(5f, size * 0.011f);
            var s = new VisualElement { pickingMode = PickingMode.Ignore };
            s.style.position = Position.Absolute;
            s.style.left = (rig.erx + 40f) * k;
            s.style.top = (rig.ery - 40f) * k;
            s.style.width = d * 0.8f;
            s.style.height = d * 1.3f;
            s.style.backgroundColor = Ui.WithAlpha(Color.white, 0.7f);
            Ui.Radius(s, d * 0.5f);
            s.style.opacity = 0f;
            return s;
        }

        public void ApplySweat(bool on, float t, float size)
        {
            if (!_active) return;
            float cycle = Mathf.Repeat(t, 1.8f) / 1.8f;
            _sweat.style.opacity = on ? Mathf.Clamp01(1f - cycle) : 0f;
            _sweat.style.translate = new Translate(0, cycle * size * 0.05f);
        }
    }
}
