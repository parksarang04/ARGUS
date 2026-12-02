using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>모든 화면의 공통 바탕. Root 하나를 GameFlow가 교체해 붙인다.</summary>
    public abstract class ScreenBase
    {
        protected readonly GameFlow Flow;
        public VisualElement Root { get; }

        protected ScreenBase(GameFlow flow)
        {
            Flow = flow;
            Root = new VisualElement();
            Ui.Fill(Root);
            Root.style.backgroundColor = Ui.Bg;
            Root.RegisterCallback<DetachFromPanelEvent>(_ => OnClosed());
        }

        /// <summary>화면 구성. GameFlow.Show 에서 한 번 호출된다.</summary>
        public abstract void Build();

        protected virtual void OnClosed() { }

        protected static VisualElement Section(string title, float pad = 28)
        {
            VisualElement box = Ui.Box(Ui.Panel, pad);
            Ui.Border(box, 1, Ui.PanelLine);
            if (!string.IsNullOrEmpty(title))
            {
                Label t = Ui.Text(title, 18, Ui.FgDim, Ui.FontKind.Mono);
                t.style.marginBottom = 14;
                t.style.letterSpacing = 2;
                box.Add(t);
            }
            return box;
        }
    }
}
