using System;
using Argus.Audio;
using Argus.Data;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>
    /// 1일차 오프닝 컷신. 브리핑 글 대신 화면 연출로 사건을 보여준다.
    /// 02:13 -> CCTV 꺼짐 -> 철문 개방과 214명 카운터 -> 신문 -> 심사 명령 도장.
    /// 샷마다 중저음 남성 내레이션(영어 음성, 한국어 자막)이 붙고, 샷 길이는 내레이션 길이에 맞춘다.
    /// </summary>
    public class OpeningCutscene : ScreenBase
    {
        private const float MinShot = 3.2f;        // 내레이션이 짧아도 샷은 이만큼은 보여 준다
        private const float AfterLine = 0.9f;      // 내레이션이 끝나고 다음 샷까지 여유
        private const float LastHold = 2.2f;       // 마지막 샷은 조금 더 머문다
        private readonly Action _onFinished;
        private VisualElement _stage;
        private Label _caption;
        private bool _done;

        public OpeningCutscene(GameFlow flow, Action onFinished) : base(flow)
        {
            _onFinished = onFinished;
        }

        public override void Build()
        {
            Root.style.backgroundColor = Color.black;
            Root.focusable = true;
            _stage = new VisualElement();
            Ui.Fill(_stage);
            _stage.style.overflow = Overflow.Hidden;
            Root.Add(_stage);
            Root.Add(new CrtOverlay());
            Root.Add(Caption());
            Root.Add(SkipButton());
            Root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) Finish(); });
            Root.schedule.Execute(() => Root.Focus()).StartingIn(50);
            Schedule();
        }

        protected override void OnClosed() => VoicePlayer.Stop();

        /// <summary>샷 5개를 차례로 잡는다. 샷 i 는 내레이션 i 와 함께 시작하고, 내레이션이 끝나면 다음 샷으로 넘어간다.</summary>
        private void Schedule()
        {
            Action[] shots = { ShotTime, ShotCctv, ShotGate, ShotNews, ShotOrder };
            SpokenLine[] lines = Flow.Chapter?.opening ?? Array.Empty<SpokenLine>();
            float t = 0f;
            for (int i = 0; i < shots.Length; i++)
            {
                SpokenLine line = i < lines.Length ? lines[i] : null;
                Action shot = shots[i];
                At(t, () => { shot(); Narrate(line); });
                t += Mathf.Max(MinShot, LineSeconds(line) + AfterLine);
            }
            At(t + LastHold, Finish);
        }

        private static float LineSeconds(SpokenLine line)
        {
            if (line == null) return 0f;
            AudioClip clip = VoicePlayer.Load("narrator", line.key);
            return clip != null ? clip.length : Mathf.Max(2f, (line.text ?? string.Empty).Length * 0.12f);
        }

        private void Narrate(SpokenLine line)
        {
            if (line == null) return;
            VoicePlayer.Play(VoicePlayer.Load("narrator", line.key));
            _caption.text = line.text;
            Anim.Fade(_caption, 0f, 1f, 0.3f);
        }

        /// <summary>영화 자막처럼 화면 아래 가운데 흰 글씨 (검은 그림자).</summary>
        private Label Caption()
        {
            _caption = Ui.Text(string.Empty, 34, Ui.Fg, Ui.FontKind.Sans);
            _caption.pickingMode = PickingMode.Ignore;
            _caption.style.position = Position.Absolute;
            _caption.style.left = 160;
            _caption.style.right = 160;
            _caption.style.bottom = 52;
            _caption.style.unityTextAlign = TextAnchor.MiddleCenter;
            _caption.style.whiteSpace = WhiteSpace.Normal;
            _caption.style.textShadow = new TextShadow { offset = new Vector2(2, 2), blurRadius = 6, color = Color.black };
            _caption.style.unityTextOutlineWidth = 0.15f;
            _caption.style.unityTextOutlineColor = Color.black;
            return _caption;
        }

        private void At(float sec, Action shot)
        {
            Anim.Delay(Root, sec, () =>
            {
                if (_done) return;
                Ui.SafeInvoke(shot);
            });
        }

        private Label SkipButton()
        {
            Label b = Ui.Button("건너뛰기  >>", Finish, 18);
            b.style.position = Position.Absolute;
            b.style.right = 36;
            b.style.bottom = 30;
            b.style.opacity = 0.75f;
            return b;
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            VoicePlayer.Stop();
            Ui.SafeInvoke(_onFinished);
        }

        private VisualElement NewShot()
        {
            _stage.Clear();
            var shot = new VisualElement();
            Ui.Fill(shot);
            _stage.Add(shot);
            Anim.Fade(shot, 0f, 1f, 0.35f);
            return shot;
        }

        private static VisualElement Still(string resource, float darken)
        {
            var img = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(img);
            Texture2D tex = Resources.Load<Texture2D>(resource);
            if (tex != null) img.style.backgroundImage = new StyleBackground(tex);
            else Debug.LogWarning($"[ARGUS] 컷신 이미지 없음: Resources/{resource}");
            img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            img.style.unityBackgroundImageTintColor = Color.Lerp(Color.white, Color.black, darken);
            return img;
        }

        private static Label Absolute(Label l, float left, float top)
        {
            l.pickingMode = PickingMode.Ignore;
            l.style.position = Position.Absolute;
            l.style.left = left;
            l.style.top = top;
            return l;
        }

        // ---- 샷 1: 시각 ----
        private void ShotTime()
        {
            VisualElement s = NewShot();
            s.style.alignItems = Align.Center;
            s.style.justifyContent = Justify.Center;
            Label time = Ui.Text(string.Empty, 72, Ui.Fg, Ui.FontKind.Mono);
            time.style.letterSpacing = 10;
            s.Add(time);
            Anim.Typewriter(time, "84.11.14   02:13", 9f);
            s.Add(RecLamp());
            for (int i = 0; i < 16; i++) Anim.Delay(s, i / 9f, () => Sfx.Play(SfxId.Type, 0.6f));
        }

        private static VisualElement RecLamp()
        {
            VisualElement row = Ui.Row();
            row.style.position = Position.Absolute;
            row.style.left = 56;
            row.style.top = 48;
            var dot = new VisualElement();
            dot.style.width = 22;
            dot.style.height = 22;
            Ui.Radius(dot, 11);
            dot.style.backgroundColor = Ui.Red;
            row.Add(dot);
            Label rec = Ui.Text("REC", 26, Ui.Fg, Ui.FontKind.Mono);
            rec.style.marginLeft = 12;
            row.Add(rec);
            dot.schedule.Execute(() => dot.style.opacity = dot.resolvedStyle.opacity > 0.5f ? 0.15f : 1f).Every(500);
            return row;
        }

        // ---- 샷 2: CCTV 꺼짐 ----
        private void ShotCctv()
        {
            VisualElement s = NewShot();
            VisualElement img = Still("Cutscene/gate_closed", 0.15f);
            s.Add(img);
            Anim.KenBurns(img, 1.0f, 1.06f, new Vector2(0, -10), 3.8f);
            s.Add(Absolute(Ui.Text("CAM 09  /  9번 게이트", 26, Ui.Fg, Ui.FontKind.Mono), 56, 48));
            Label clock = Absolute(Ui.Text("02:13:00", 26, Ui.Fg, Ui.FontKind.Mono), 1680, 48);
            s.Add(clock);
            int sec = 0;
            clock.schedule.Execute(() => clock.text = $"02:13:{++sec:00}").Every(1000);
            Anim.Delay(s, 2.4f, () => SignalLost(s));
        }

        private static void SignalLost(VisualElement s)
        {
            Sfx.Play(SfxId.Error);
            var noise = new CrtOverlay(0.95f, 0.4f);
            s.Add(noise);
            VisualElement box = Ui.Box(Color.black, 22);
            box.style.position = Position.Absolute;
            box.style.alignSelf = Align.Center;
            box.style.top = Length.Percent(44);
            box.Add(Ui.Text("신호 없음", 44, Ui.Fg, Ui.FontKind.SansBold));
            s.Add(box);
            box.schedule.Execute(() => box.style.opacity = box.resolvedStyle.opacity > 0.5f ? 0.2f : 1f).Every(180);
        }

        // ---- 샷 3: 철문 개방, 214명 ----
        private void ShotGate()
        {
            VisualElement s = NewShot();
            VisualElement img = Still("Cutscene/gate_open", 0.1f);
            s.Add(img);
            Anim.KenBurns(img, 1.0f, 1.14f, Vector2.zero, 3.6f);
            VisualElement panel = Ui.Box(Ui.WithAlpha(Color.black, 0.72f), 30);
            panel.style.position = Position.Absolute;
            panel.style.left = 56;
            panel.style.bottom = 150;
            panel.Add(Ui.Text("02:13 - 02:20   /   7분", 24, Ui.FgDim, Ui.FontKind.Mono));
            Label count = Ui.Text("0명", 150, Ui.Fg, Ui.FontKind.SansBold);
            panel.Add(count);
            s.Add(panel);
            Anim.Count(count, 0, 214, 2.6f, "{0}명");
            for (int i = 0; i < 12; i++) Anim.Delay(s, i * 0.2f, () => Sfx.Play(SfxId.Click, 0.5f));
        }

        // ---- 샷 4: 신문 ----
        private void ShotNews()
        {
            VisualElement s = NewShot();
            s.style.backgroundColor = Ui.Hex("#111111");
            s.style.alignItems = Align.Center;
            s.style.justifyContent = Justify.Center;
            VisualElement paper = Ui.Box(Ui.Paper, 48);
            paper.style.width = 1100;
            paper.style.rotate = new Rotate(Angle.Degrees(-3f));
            paper.Add(Ui.Text("카르넬 일보   /   84년 11월 14일 호외", 22, Ui.InkSoft, Ui.FontKind.Mono));
            var rule = new VisualElement();
            rule.style.height = 3;
            rule.style.backgroundColor = Ui.Ink;
            rule.style.marginTop = 10;
            rule.style.marginBottom = 18;
            paper.Add(rule);
            paper.Add(Ui.Text("통상위원 발레크 사망", 84, Ui.Ink, Ui.FontKind.Serif));
            Label sub = Ui.Text("9번 게이트, 7분간 열려 있었다", 36, Ui.InkSoft, Ui.FontKind.Serif);
            sub.style.marginTop = 10;
            paper.Add(sub);
            s.Add(paper);
            Anim.SlideIn(paper, 80f, 0.5f);
            Sfx.Play(SfxId.Paper);
        }

        private static void StampOrder(VisualElement card)
        {
            Sfx.Play(SfxId.Stamp);
            VisualElement stamp = StampFx.Stamp(card, "심사 개시", Ui.Red, -10f, 54);
            if (stamp == null) return;
            stamp.style.top = Length.Percent(58);
            stamp.style.left = Length.Percent(46);
            stamp.style.right = Length.Percent(4);
        }

        // ---- 샷 5: 심사 명령 ----
        private void ShotOrder()
        {
            VisualElement s = NewShot();
            VisualElement img = Still("Cutscene/desk_doc", 0.55f);
            s.Add(img);
            Anim.KenBurns(img, 1.08f, 1.0f, Vector2.zero, 4f);
            s.style.alignItems = Align.Center;
            s.style.justifyContent = Justify.Center;
            VisualElement card = Ui.Box(Ui.Hex("#e6e0d2"), 44);
            card.style.width = 760;
            card.Add(Ui.Text("카르넬 국가안전부", 22, Ui.InkSoft, Ui.FontKind.Mono));
            Label title = Ui.Text("심사 명령", 70, Ui.Ink, Ui.FontKind.SansBold);
            title.style.marginTop = 6;
            card.Add(title);
            card.Add(Ui.Text("9번 게이트 관련자 전원", 32, Ui.Ink, Ui.FontKind.Serif));
            card.Add(Ui.Text("담당: 심문관 (당신)", 26, Ui.InkSoft, Ui.FontKind.Mono));
            s.Add(card);
            Anim.SlideIn(card, 40f, 0.4f);
            Anim.Delay(s, 1.3f, () => StampOrder(card));
            Label day = Ui.Text("84.11.15   첫 출근", 28, Ui.Fg, Ui.FontKind.Mono);
            day.style.marginTop = 40;
            day.style.opacity = 0f;
            s.Add(day);
            Anim.Delay(s, 2.4f, () => Anim.Fade(day, 0f, 1f, 0.6f));
        }
    }
}
