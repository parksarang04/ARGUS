using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI
{
    /// <summary>UI Toolkit 스케줄러 기반의 간단한 트윈 모음.</summary>
    public static class Anim
    {
        private const long FrameMs = 16;

        /// <summary>0~1 진행도를 매 프레임 넘겨주는 기본 트윈.</summary>
        public static void Run(VisualElement e, float seconds, Action<float> step, Action done = null)
        {
            if (e == null) return;
            float start = Time.realtimeSinceStartup;
            bool finished = false;
            e.schedule.Execute(() =>
            {
                float t = seconds <= 0f ? 1f : Mathf.Clamp01((Time.realtimeSinceStartup - start) / seconds);
                Ui.SafeInvoke(() => step(t));
                if (t >= 1f && !finished)
                {
                    finished = true;
                    Ui.SafeInvoke(done);
                }
            }).Every(FrameMs).Until(() => finished);
        }

        public static void Fade(VisualElement e, float from, float to, float seconds, Action done = null)
        {
            e.style.opacity = from;
            Run(e, seconds, t => e.style.opacity = Mathf.Lerp(from, to, EaseOut(t)), done);
        }

        public static void SlideIn(VisualElement e, float fromY, float seconds)
        {
            Run(e, seconds, t =>
            {
                e.style.translate = new Translate(0, Mathf.Lerp(fromY, 0, EaseOut(t)));
                e.style.opacity = t;
            });
        }

        public static void Slam(VisualElement e, float seconds, Action done = null)
        {
            Run(e, seconds, t =>
            {
                float s = Mathf.Lerp(2.2f, 1f, EaseIn(t));
                e.style.scale = new Scale(new Vector3(s, s, 1f));
                e.style.opacity = Mathf.Clamp01(t * 2.5f);
            }, done);
        }

        public static void Shake(VisualElement e, float seconds = 0.3f, float amp = 10f)
        {
            Run(e, seconds, t =>
            {
                float x = Mathf.Sin(t * 40f) * amp * (1f - t);
                e.style.translate = new Translate(x, 0);
            });
        }

        public static void Typewriter(Label label, string full, float charsPerSec, Action done = null)
        {
            if (label == null) return;
            full ??= string.Empty;
            float seconds = full.Length / Mathf.Max(1f, charsPerSec);
            label.text = string.Empty;
            Run(label, seconds, t =>
            {
                int n = Mathf.Clamp(Mathf.CeilToInt(full.Length * t), 0, full.Length);
                label.text = full.Substring(0, n);
            }, done);
        }

        /// <summary>정지 화면을 천천히 밀고 당기는 켄 번스 효과.</summary>
        public static void KenBurns(VisualElement e, float fromScale, float toScale, Vector2 drift, float seconds)
        {
            Run(e, seconds, t =>
            {
                float s = Mathf.Lerp(fromScale, toScale, t);
                e.style.scale = new Scale(new Vector3(s, s, 1f));
                e.style.translate = new Translate(drift.x * t, drift.y * t);
            });
        }

        /// <summary>숫자를 from 에서 to 까지 올리는 카운터.</summary>
        public static void Count(Label label, int from, int to, float seconds, string format = "{0}")
        {
            Run(label, seconds, t =>
            {
                int v = Mathf.RoundToInt(Mathf.Lerp(from, to, EaseOut(t)));
                label.text = string.Format(format, v);
            });
        }

        public static void Delay(VisualElement e, float seconds, Action action)
        {
            e?.schedule.Execute(() => Ui.SafeInvoke(action)).StartingIn((long)(seconds * 1000f));
        }

        public static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        public static float EaseIn(float t) => t * t * t;
    }
}
