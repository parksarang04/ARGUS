using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>피의자 패널: 얼굴, 이름/나이/직업, 연행 사유, 상부 쪽지.</summary>
    public class SuspectCard : VisualElement
    {
        public PortraitElement Portrait { get; }

        public SuspectCard(SuspectData s, bool isDetainTarget)
        {
            style.flexShrink = 0;
            Portrait = new PortraitElement(s.id);
            Portrait.style.height = 380;
            Ui.Border(Portrait, 1, Ui.PanelLine);
            Add(Portrait);

            Label name = Ui.Text($"{s.name}, {s.age}", 32, Ui.Fg, Ui.FontKind.SansBold);
            name.style.marginTop = 14;
            Add(name);
            Add(Ui.Text(s.job, 20, Ui.FgDim));

            Label reason = Ui.Text($"연행 사유: {s.reason}", 18, Ui.Fg);
            reason.style.marginTop = 10;
            Add(reason);

            if (isDetainTarget) Add(DetainPin());
        }

        private static VisualElement DetainPin()
        {
            VisualElement pin = Ui.Box(Ui.Hex("#efe9da"), 12);
            pin.style.marginTop = 12;
            pin.style.borderLeftWidth = 6;
            pin.style.borderLeftColor = Ui.Red;
            pin.style.rotate = new Rotate(Angle.Degrees(-1.5f));
            pin.Add(Ui.Text("상부 쪽지: 이 사람은 구금.", 18, Ui.Ink, Ui.FontKind.Mono));
            return pin;
        }
    }
}
