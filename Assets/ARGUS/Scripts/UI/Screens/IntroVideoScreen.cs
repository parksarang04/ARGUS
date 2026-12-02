using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace Argus.UI.Screens
{
    /// <summary>
    /// 인트로 영상 (StreamingAssets/ARGUS_Intro.mp4). 클릭, Space, Esc 로 건너뛴다.
    /// 파일이 없거나 재생 오류가 나면 바로 다음 화면으로 넘어간다.
    /// </summary>
    public class IntroVideoScreen : ScreenBase
    {
        public const string FileName = "ARGUS_Intro.mp4";

        private readonly Action _onFinished;
        private VideoPlayer _player;
        private RenderTexture _rt;
        private bool _done;

        public IntroVideoScreen(GameFlow flow, Action onFinished) : base(flow)
        {
            _onFinished = onFinished;
        }

        public static bool Exists() => File.Exists(Path.Combine(Application.streamingAssetsPath, FileName));

        public override void Build()
        {
            Root.style.backgroundColor = Color.black;
            Root.focusable = true;
            var screen = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(screen);
            Root.Add(screen);
            Root.Add(SkipHint());
            Ui.OnClick(Root, Finish);
            Root.RegisterCallback<KeyDownEvent>(OnKey);
            Root.schedule.Execute(() => Root.Focus()).StartingIn(50);
            try
            {
                StartPlayer(screen);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ARGUS] 인트로 영상 재생 불가, 건너뜀: {e.Message}");
                Root.schedule.Execute(Finish).StartingIn(600); // 화면 전환 연타 방지 시간(0.4초)보다 길게
            }
        }

        private static Label SkipHint()
        {
            Label hint = Ui.Text("클릭하면 건너뛰기  >>", 18, Ui.FgDim, Ui.FontKind.Mono);
            hint.pickingMode = PickingMode.Ignore;
            hint.style.position = Position.Absolute;
            hint.style.right = 40;
            hint.style.bottom = 30;
            hint.style.opacity = 0.7f;
            return hint;
        }

        private void StartPlayer(VisualElement screen)
        {
            if (Flow.Host == null) throw new InvalidOperationException("영상 재생용 GameObject 없음");
            _rt = new RenderTexture(1920, 1080, 0);
            _player = Flow.Host.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.source = VideoSource.Url;
            _player.url = Path.Combine(Application.streamingAssetsPath, FileName);
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _rt;
            _player.audioOutputMode = VideoAudioOutputMode.Direct;
            _player.isLooping = false;
            _player.prepareCompleted += p => p.Play();
            _player.loopPointReached += _ => Finish();
            _player.errorReceived += (_, msg) => { Debug.LogWarning($"[ARGUS] 인트로 영상 오류: {msg}"); Finish(); };
            screen.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(_rt));
            screen.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            _player.Prepare();
        }

        private void OnKey(KeyDownEvent e)
        {
            if (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return) Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            Cleanup();
            Ui.SafeInvoke(_onFinished);
        }

        protected override void OnClosed() => Cleanup();

        private void Cleanup()
        {
            if (_player != null)
            {
                _player.Stop();
                UnityEngine.Object.Destroy(_player);
                _player = null;
            }
            if (_rt != null)
            {
                _rt.Release();
                UnityEngine.Object.Destroy(_rt);
                _rt = null;
            }
        }
    }
}
