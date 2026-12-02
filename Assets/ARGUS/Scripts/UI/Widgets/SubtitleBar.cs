using System;
using Argus.UI.Room;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>
    /// 대화 자막. 피의자 대사(음성은 영어)와 심문관(플레이어) 대사를 한국어로 보여준다.
    /// 금속 테두리 안에 검은 판 (취조실 소품 재질).
    /// </summary>
    public class SubtitleBar : VisualElement
    {
        private readonly Label _speaker;
        private readonly Label _text;
        private IVisualElementScheduledItem _hide;

        /// <summary>설정하면 자막 상자를 띄우지 않고 이쪽으로 넘긴다 (취조실: 진술 띠에 대사를 띄움).</summary>
        public Action<string, string, bool, float> Redirect;

        public SubtitleBar()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 420;
            style.right = 420;
            style.top = 470;
            style.alignItems = Align.Center;
            VisualElement frame = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Pad(frame, 9);
            RoomStyle.Metal(frame);
            VisualElement box = Ui.Box(Ui.WithAlpha(Ui.Hex("#0c0c0d"), 0.92f), 16);
            box.pickingMode = PickingMode.Ignore;
            box.style.alignItems = Align.Center;
            box.style.minWidth = 520;
            frame.Add(box);
            _speaker = Ui.Text(string.Empty, 15, Ui.FgDim, Ui.FontKind.Mono);
            _speaker.pickingMode = PickingMode.Ignore;
            _text = Ui.Text(string.Empty, 26, Ui.Fg);
            _text.pickingMode = PickingMode.Ignore;
            _text.style.unityTextAlign = TextAnchor.MiddleCenter;
            box.Add(_speaker);
            box.Add(_text);
            Add(frame);
            style.display = DisplayStyle.None;
        }

        public void Show(string speaker, string text, bool isPlayer, float seconds)
        {
            if (Redirect != null)
            {
                Redirect(speaker, text, isPlayer, seconds);
                return;
            }
            _hide?.Pause();
            style.display = DisplayStyle.Flex;
            _speaker.text = speaker;
            _text.text = text;
            _text.style.color = isPlayer ? Ui.Hex("#b9c4c9") : Ui.Fg;
            _text.style.unityFontStyleAndWeight = isPlayer ? FontStyle.Italic : FontStyle.Normal;
            Anim.Fade(this, 0f, 1f, 0.15f);
            _hide = schedule.Execute(() => style.display = DisplayStyle.None)
                .StartingIn((long)(Mathf.Max(1f, seconds) * 1000f));
        }
    }
}
