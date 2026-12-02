using System;
using System.Collections.Generic;
using Argus.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Widgets
{
    /// <summary>공식 신원 기록 서류. 항목을 눌러 [이의]의 근거로 짚는다.</summary>
    public class DocumentPanel : VisualElement
    {
        private readonly Dictionary<string, VisualElement> _rows = new Dictionary<string, VisualElement>();
        private readonly HashSet<string> _proven = new HashSet<string>();
        private string _selectedKey;

        public event Action<DocField> Selected;

        /// <summary>지금 고른 서류 항목 줄 (빨간 실 연결용). 없으면 null.</summary>
        public VisualElement SelectedRow => _selectedKey != null && _rows.TryGetValue(_selectedKey, out VisualElement v) ? v : null;

        /// <summary>서류 항목 줄들이 들어 있는 영역 (튜토리얼 안내 위치용).</summary>
        public VisualElement RowsArea { get; }

        private readonly float _scale;

        /// <param name="compact">테이블 위에 놓인 작은 서류로 그릴지 여부 (취조실 1인칭 화면).</param>
        public DocumentPanel(SuspectData suspect, bool compact = false)
        {
            _scale = compact ? 0.74f : 1f;
            style.backgroundColor = Ui.Paper;
            Ui.Pad(this, compact ? 24 : 40);
            if (!compact) style.flexGrow = 1;
            Add(Header(suspect, compact));
            RowsArea = Ui.Column();
            Add(RowsArea);
            foreach (DocField d in suspect.docs) RowsArea.Add(BuildRow(d));
            Label hint = Ui.Text("항목을 눌러 근거로 짚는다", Px(16), Ui.InkSoft, Ui.FontKind.Mono);
            hint.style.marginTop = Px(18);
            Add(hint);
        }

        private int Px(float v) => Mathf.RoundToInt(v * _scale);

        private VisualElement Header(SuspectData s, bool compact)
        {
            VisualElement h = Ui.Column();
            h.style.borderBottomWidth = 2;
            h.style.borderBottomColor = Ui.Ink;
            h.style.paddingBottom = Px(12);
            h.style.marginBottom = Px(12);
            h.Add(Ui.Text("카르넬 국가안전부  /  공식 신원 기록", Px(16), Ui.InkSoft, Ui.FontKind.Mono));
            Label n = Ui.Text($"{s.name}  ({s.age})  {(compact ? s.job : string.Empty)}", Px(34), Ui.Ink, Ui.FontKind.Serif);
            n.style.marginTop = 4;
            h.Add(n);
            if (compact && !string.IsNullOrEmpty(s.reason))
            {
                h.Add(Ui.Text($"연행 사유: {s.reason}", 14, Ui.InkSoft, Ui.FontKind.Sans));
            }
            return h;
        }

        private VisualElement BuildRow(DocField d)
        {
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.FlexStart;
            row.style.paddingTop = Px(10);
            row.style.paddingBottom = Px(10);
            row.style.paddingLeft = Px(10);
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = Ui.PaperDim;
            Label label = Ui.Text(d.label, Px(17), Ui.InkSoft, Ui.FontKind.Mono);
            label.style.width = Px(210);
            label.pickingMode = PickingMode.Ignore;
            Label value = Ui.Text(d.value, Px(23), Ui.Ink, Ui.FontKind.Serif);
            value.style.flexGrow = 1;
            value.style.flexShrink = 1;
            value.pickingMode = PickingMode.Ignore;
            row.Add(label);
            row.Add(value);
            Ui.OnClick(row, () => OnClick(d));
            _rows[d.key] = row;
            return row;
        }

        private void OnClick(DocField d)
        {
            _selectedKey = _selectedKey == d.key ? null : d.key;
            RefreshSelection();
            Selected?.Invoke(_selectedKey == null ? null : d);
        }

        /// <summary>라운드가 넘어가며 새로 붙는 서류 항목. "신규" 표시를 단다.</summary>
        public void AddRows(DocField[] docs)
        {
            foreach (DocField d in docs ?? Array.Empty<DocField>())
            {
                if (d == null || _rows.ContainsKey(d.key)) continue;
                VisualElement row = BuildRow(d);
                Label tag = Ui.Text("신규", Px(14), Ui.Red, Ui.FontKind.SansBold);
                tag.pickingMode = PickingMode.Ignore;
                row.Add(tag);
                RowsArea.Add(row);
                Anim.SlideIn(row, 16f, 0.35f);
            }
        }

        public void ClearSelection()
        {
            _selectedKey = null;
            RefreshSelection();
        }

        public void MarkProven(string key)
        {
            if (!_rows.TryGetValue(key, out VisualElement row) || !_proven.Add(key)) return;
            Label tag = Ui.Text("모순", 16, Ui.Red, Ui.FontKind.SansBold);
            Ui.Border(tag, 2, Ui.Red);
            tag.style.paddingLeft = 6;
            tag.style.paddingRight = 6;
            tag.style.rotate = new Rotate(Angle.Degrees(-6f));
            tag.pickingMode = PickingMode.Ignore;
            row.Add(tag);
            Anim.Slam(tag, 0.15f);
        }

        private void RefreshSelection()
        {
            foreach (KeyValuePair<string, VisualElement> kv in _rows)
            {
                bool on = kv.Key == _selectedKey;
                kv.Value.style.backgroundColor = on ? Ui.Hex("#c9c1ad") : Color.clear;
                kv.Value.style.borderLeftWidth = on ? 5 : 0;
                kv.Value.style.borderLeftColor = Ui.Ink;
            }
        }
    }
}
