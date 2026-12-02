using Argus.Data;
using Argus.UI.Widgets;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>
    /// 상관 무전 안내 (그날 첫 피의자만). 강의 대신 플레이어가 그 일을 해야 할 순간에 한 마디씩 끼어든다.
    /// 1일차 첫 피의자에게는 누를 곳을 노란 포스트잇 테두리로 함께 짚어 준다.
    /// </summary>
    public partial class DeskScreen
    {
        private static readonly UnityEngine.Vector2 FaceTipAt = new UnityEngine.Vector2(1390f, 260f);   // 무전 창 아래 (대사 띠와 안 겹침)
        private SupervisorRadio _radio;
        private DeskTutorial _pointer;

        private bool IsFirstOfDay => Session.State.SuspectIndex == 0;
        private bool IsTutorial => IsFirstOfDay && Session.State.DayIndex == 0;

        private void StartCoach()
        {
            if (!IsFirstOfDay) return;
            DayData day = Session.CurrentDay;
            _radio = new SupervisorRadio(day.dialogue);
            Root.Add(_radio);
            if (IsTutorial)
            {
                _pointer = new DeskTutorial();
                Root.Add(_pointer);
            }
            Anim.Delay(Root, 1.0f, () => CoachFire("enter"));
        }

        /// <summary>사건 알림: 무전 대사(있으면 한 번)와 안내 테두리를 바꾼다.</summary>
        private void CoachFire(string evt)
        {
            _radio?.Fire(evt);
            if (_pointer == null) return;
            switch (evt)
            {
                case "enter": _pointer.PointAt(_recorder.RecButton, "REC를 눌러 녹음을 시작한다", FaceTipAt); break;
                case "recorded": _pointer.PointAt(_pressButton, "진술을 넘겨 보며 [추궁]", FaceTipAt); break;
                case "deflect": _pointer.PointAt(_stanceButton, "안 통하면 표정을 보고 접근을 바꾼다", FaceTipAt); break;
                case "desk": _pointer.PointAt(_deskButton, "모순은 서류에서 찾는다", FaceTipAt); break;
                case "deskOpen":
                    if (_iq.Confessed) _pointer.Point(_verdictRow, "처분 도장을 길게 눌러 찍는다", true);
                    else _pointer.Point(_paper.List, "진술 한 줄 + 서류 항목 한 줄을 짚고 [이의]");
                    break;
                case "final": _pointer.PointAt(_deskButton, "서류 보기 -> 처분 도장", FaceTipAt); break;
                case "rec":
                case "break": _pointer.Hide(); break;
            }
        }
    }
}
