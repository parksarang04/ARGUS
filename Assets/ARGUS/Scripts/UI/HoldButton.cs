using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI
{
    /// <summary>
    /// 길게 눌러 확정하는 도장 버튼 (GDD D.3: 처분은 길게 눌러 확정, 취소 불가).
    /// </summary>
    public class HoldButton : VisualElement
    {
        private readonly VisualElement _fill;
        private readonly float _holdSeconds;
        private readonly Action _onConfirm;
        private float _pressStart = -1f;
        private bool _locked;
        private IVisualElementScheduledItem _tick;

        public HoldButton(string text, Color accent, float holdSeconds, Action onConfirm)
        {
            _holdSeconds = Mathf.Max(0.1f, holdSeconds);
            _onConfirm = onConfirm;
            style.backgroundColor = Ui.Panel;
            Ui.Border(this, 2, accent);
            style.overflow = Overflow.Hidden;
            style.justifyContent = Justify.Center;
            style.minWidth = 190;
            style.height = 74;

            _fill = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(_fill);
            _fill.style.right = StyleKeyword.Auto;
            _fill.style.width = Length.Percent(0);
            _fill.style.backgroundColor = Ui.WithAlpha(accent, 0.35f);
            Add(_fill);

            Label label = Ui.Text(text, 24, Ui.Fg, Ui.FontKind.SansBold);
            label.pickingMode = PickingMode.Ignore;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            Add(label);
            RegisterPointer();
        }

        public void SetLocked(bool locked)
        {
            _locked = locked;
            style.opacity = locked ? 0.35f : 1f;
            if (locked) Cancel();
        }

        private void RegisterPointer()
        {
            RegisterCallback<PointerDownEvent>(OnDown);
            RegisterCallback<PointerUpEvent>(_ => Cancel());
            RegisterCallback<PointerLeaveEvent>(_ => Cancel());
        }

        private void OnDown(PointerDownEvent evt)
        {
            if (_locked || evt.button != 0) return;
            _pressStart = Time.realtimeSinceStartup;
            _tick?.Pause();
            _tick = schedule.Execute(Tick).Every(16);
        }

        private void Tick()
        {
            if (_pressStart < 0f) return;
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - _pressStart) / _holdSeconds);
            _fill.style.width = Length.Percent(t * 100f);
            if (t < 1f) return;
            Cancel();
            SetLocked(true);
            Ui.SafeInvoke(_onConfirm);
        }

        private void Cancel()
        {
            _pressStart = -1f;
            _tick?.Pause();
            _fill.style.width = Length.Percent(0);
        }
    }
}
