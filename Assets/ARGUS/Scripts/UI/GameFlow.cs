using System;
using Argus.Core;
using Argus.Data;
using Argus.UI.Screens;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI
{
    /// <summary>
    /// 화면 흐름: 타이틀 -> 아침 -> 취조 책상(피의자 n명) -> 일과 정산 -> 다음 날 ... -> 슬라이스 종료.
    /// </summary>
    public class GameFlow
    {
        private readonly VisualElement _host;
        private readonly ChapterData _chapter;
        private const float TransitionGuard = 0.4f;
        private ScreenBase _current;
        private float _lastShow = -10f;

        public GameSession Session { get; private set; }
        public ChapterData Chapter => _chapter;

        /// <summary>영상 재생 등 컴포넌트를 붙일 GameObject.</summary>
        public GameObject Host { get; }

        public GameFlow(VisualElement host, ChapterData chapter, GameObject hostObject)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _chapter = chapter;
            Host = hostObject;
        }

        /// <summary>게임 첫 진입: 인트로 영상이 있으면 틀고, 끝나면 시작화면.</summary>
        public void Boot()
        {
            if (IntroVideoScreen.Exists()) PlayIntro();
            else ShowTitle();
        }

        public void PlayIntro() => Show(new IntroVideoScreen(this, ShowTitle));

        public void ShowTitle() => Show(new TitleScreen(this));

        public void NewGame()
        {
            if (_chapter == null)
            {
                Debug.LogError("[ARGUS] 장 데이터가 없어 새 게임을 시작할 수 없음");
                return;
            }
            Session = new GameSession(_chapter);
            Session.StartDay(0);
            ShowDayIntro();
        }

        /// <summary>그날 컷신이 있으면 먼저 보여주고 아침 화면으로 간다.</summary>
        private void ShowDayIntro()
        {
            if (Session.CurrentDay.cutscene == "opening")
            {
                Show(new OpeningCutscene(this, ShowMorning));
                return;
            }
            ShowMorning();
        }

        public void ShowMorning() => Show(new MorningScreen(this));

        public void ShowDesk()
        {
            if (Session.CurrentSuspect == null)
            {
                ShowDayEnd();
                return;
            }
            Show(new DeskScreen(this, Session.CurrentSuspect));
        }

        public void ShowDayEnd() => Show(new DayEndScreen(this));

        public void NextDay()
        {
            if (Session.HasNextDay)
            {
                Session.StartDay(Session.State.DayIndex + 1);
                ShowDayIntro();
                return;
            }
            Show(new SliceEndScreen(this));
        }

        private void Show(ScreenBase screen)
        {
            float now = Time.realtimeSinceStartup;
            if (now - _lastShow < TransitionGuard) return; // 연타로 화면이 두 번 넘어가는 것 방지
            _lastShow = now;
            try
            {
                _current?.Root.RemoveFromHierarchy();
                _current = screen;
                screen.Build();
                _host.Add(screen.Root);
                Anim.Fade(screen.Root, 0f, 1f, 0.35f);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ARGUS] 화면 전환 실패 ({screen?.GetType().Name}): {e}");
            }
        }
    }
}
