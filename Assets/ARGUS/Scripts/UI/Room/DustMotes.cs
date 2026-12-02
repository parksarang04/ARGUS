using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Room
{
    /// <summary>전등 빛 기둥 안에서 천천히 떠다니는 먼지. 빛 기둥(사다리꼴) 안에서만 보인다.</summary>
    public class DustMotes : VisualElement
    {
        private const int Count = 70;
        private const float TopHalfWidth = 90f;     // 전등 갓 아래 빛 기둥 절반 너비
        private const float BottomHalfWidth = 470f; // 테이블 높이에서 빛 기둥 절반 너비

        private readonly float _lampX, _top, _bottom;
        private readonly Vector2[] _pos = new Vector2[Count];
        private readonly Vector2[] _vel = new Vector2[Count];
        private readonly float[] _size = new float[Count];
        private readonly System.Random _rng = new System.Random();

        public DustMotes(float lampX, float top, float bottom)
        {
            _lampX = lampX;
            _top = top;
            _bottom = bottom;
            pickingMode = PickingMode.Ignore;
            Ui.Fill(this);
            for (int i = 0; i < Count; i++) Respawn(i, true);
            generateVisualContent += Draw;
            schedule.Execute(Step).Every(33);
        }

        private float R => (float)_rng.NextDouble();

        private void Respawn(int i, bool anywhere)
        {
            float y = anywhere ? Mathf.Lerp(_top, _bottom, R) : _top + R * 40f;
            _pos[i] = new Vector2(_lampX + (R * 2f - 1f) * HalfWidthAt(y), y);
            _vel[i] = new Vector2((R - 0.5f) * 0.25f, 0.08f + R * 0.18f);
            _size[i] = 1f + R * 2.2f;
        }

        private float HalfWidthAt(float y)
        {
            float t = Mathf.InverseLerp(_top, _bottom, y);
            return Mathf.Lerp(TopHalfWidth, BottomHalfWidth, t);
        }

        private void Step()
        {
            try
            {
                for (int i = 0; i < Count; i++)
                {
                    _vel[i].x += (R - 0.5f) * 0.03f;
                    _pos[i] += _vel[i];
                    if (_pos[i].y > _bottom || Mathf.Abs(_pos[i].x - _lampX) > HalfWidthAt(_pos[i].y)) Respawn(i, false);
                }
                MarkDirtyRepaint();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void Draw(MeshGenerationContext ctx)
        {
            Painter2D p = ctx.painter2D;
            for (int i = 0; i < Count; i++)
            {
                float edge = 1f - Mathf.Abs(_pos[i].x - _lampX) / HalfWidthAt(_pos[i].y);
                p.fillColor = new Color(1f, 0.96f, 0.86f, 0.25f + 0.35f * edge);
                p.BeginPath();
                p.Arc(_pos[i], _size[i], Angle.Degrees(0), Angle.Degrees(360));
                p.Fill();
            }
        }
    }
}
