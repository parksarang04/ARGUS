using System;
using Argus.Audio;
using Argus.Core;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>유혹 이벤트: 책상 위에 놓인 봉투. 가져가거나 두고 간다 (GDD 1.7, D.6).</summary>
    public static class TemptationModal
    {
        public static void Show(VisualElement root, GameSession session, Action onClosed)
        {
            TemptationData t = session.CurrentDay.temptation;
            if (t == null || !t.IsValid)
            {
                Ui.SafeInvoke(onClosed);
                return;
            }
            VisualElement dim = Ui.Box(Ui.WithAlpha(Color.black, 0.78f));
            Ui.Fill(dim);
            dim.style.alignItems = Align.Center;
            dim.style.justifyContent = Justify.Center;
            dim.Add(Envelope(t, take => Resolve(dim, session, t, take, onClosed)));
            root.Add(dim);
            Anim.Fade(dim, 0f, 1f, 0.3f);
            Sfx.Play(SfxId.Paper);
        }

        private static VisualElement Envelope(TemptationData t, Action<bool> choose)
        {
            VisualElement env = Ui.Box(Ui.Hex("#a08a68"), 40);
            env.style.width = 760;
            env.style.rotate = new Rotate(Angle.Degrees(-1.5f));
            env.Add(Ui.Text(t.text, 24, Ui.Ink, Ui.FontKind.Serif));

            VisualElement note = Ui.Box(Ui.Hex("#efe9da"), 18);
            note.style.marginTop = 20;
            note.style.width = 380;
            note.Add(Ui.Text($"\"{t.note}\"", 22, Ui.Ink, Ui.FontKind.Mono));
            env.Add(note);

            VisualElement row = Ui.Row();
            row.style.marginTop = 28;
            row.style.justifyContent = Justify.FlexEnd;
            row.Add(Ui.Button($"가져간다 (+{t.tickets}장)", () => choose(true), 22, true));
            Label leave = Ui.Button("두고 간다", () => choose(false), 22);
            leave.style.marginLeft = 14;
            row.Add(leave);
            env.Add(row);
            Anim.SlideIn(env, 40f, 0.4f);
            return env;
        }

        private static void Resolve(VisualElement dim, GameSession s, TemptationData t, bool take, Action onClosed)
        {
            if (s.State.Today.TemptationResolved) return;
            s.ResolveTemptation(take, t.tickets);
            Sfx.Play(take ? SfxId.Paper : SfxId.Click);
            Anim.Fade(dim, 1f, 0f, 0.3f, () =>
            {
                dim.RemoveFromHierarchy();
                Ui.SafeInvoke(onClosed);
            });
        }
    }
}
