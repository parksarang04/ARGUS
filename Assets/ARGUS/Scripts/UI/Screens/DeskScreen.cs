using System.Collections.Generic;
using Argus.Audio;
using Argus.Core;
using Argus.Data;
using Argus.UI.Puppet;
using Argus.UI.Room;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>
    /// 1인칭 취조실. 두 가지 시점을 카메라로 오간다.
    /// - 얼굴 보기: 피의자를 크게 보며 녹음(REC) -> 진술을 넘겨 보며 [추궁] (압박/회유, 녹음기 끄면 강압) -> [침묵]
    /// - 책상 보기: 기록지의 진술과 서류 항목을 짚어 [이의], 질문 카드, 처분 도장
    /// 모순을 깨면 피의자가 무너지고 다음 라운드(새 서류 + 새 진술)로 넘어간다. 마지막 라운드를 깨면 자백.
    /// 파일 구성: DeskScreen(화면 구성) / .Talk(얼굴 보기 행동) / .Desk(책상 행동, 처분) / .Coach(상관 무전 안내)
    /// </summary>
    public partial class DeskScreen : ScreenBase
    {
        private const float HoldSeconds = 0.7f;
        private const float PuppetSize = 700f;
        private static readonly Vector2 FaceFocus = new Vector2(960f, 450f);

        private readonly SuspectData _suspect;
        private readonly Interrogation _iq;
        private readonly List<HoldButton> _verdictButtons = new List<HoldButton>();
        private VisualElement _room, _desk, _faceHud;
        private CameraRig _cam;
        private Cinematics _fx;
        private SuspectPuppet _puppet;
        private TapeRecorder _recorder, _deskRecorder;
        private Label _deskCaption;
        private StatementCarousel _carousel;
        private DocumentPanel _docs;
        private TranscriptPaper _paper;
        private QuestionCards _questions;
        private SubtitleBar _subtitle;
        private FactTray _tray;
        private Label _prompt;
        private InterrogationDirector _director;
        private bool _decided;

        public DeskScreen(GameFlow flow, SuspectData suspect) : base(flow)
        {
            _suspect = suspect;
            _iq = new Interrogation(suspect);
        }

        private GameSession Session => Flow.Session;

        public override void Build()
        {
            Root.style.backgroundColor = Color.black;
            Root.style.overflow = Overflow.Hidden;
            Root.Add(_room = BuildRoom());
            Root.Add(_desk = BuildDesk());
            Root.Add(_fx = new Cinematics());
            Root.Add(RoomArt.Flicker());
            BuildHud();
            _cam = new CameraRig(_room, _desk, FaceFocus);
            _cam.ViewChanged += OnViewChanged;
            _cam.Settled += OnViewSettled;
            _cam.Snap(CameraRig.FaceZoom, false);
            _director = new InterrogationDirector(_suspect, _puppet, _subtitle, Root);
            Root.Add(new CrtOverlay(0.035f, 0.08f));
            Ambient.Room(0.55f);
            SetActionsEnabled(false);
            StartCoach();
            Sfx.Play(SfxId.Paper);
        }

        protected override void OnClosed()
        {
            VoicePlayer.Stop();
            Ambient.Tension(0f);
        }

        private static VisualElement At(VisualElement e, float left, float top, float width = -1f)
        {
            e.style.position = Position.Absolute;
            e.style.left = left;
            e.style.top = top;
            if (width > 0f) e.style.width = width;
            return e;
        }

        // ---------- 방 (카메라가 움직이는 층) ----------
        private VisualElement BuildRoom()
        {
            var room = new VisualElement();
            Ui.Fill(room);
            room.Add(RoomArt.Backdrop());
            _puppet = new SuspectPuppet(_suspect, PuppetSize);
            room.Add(At(_puppet, (1920f - PuppetSize) * 0.5f, 220f));
            Anim.Fade(_puppet, 0f, 1f, 0.8f);
            room.Add(RoomArt.Dust());
            room.Add(RoomArt.TableFront());
            room.Add(RoomArt.Prop("mic", 400f, 770f, 150f, 0f));
            room.Add(RoomArt.Prop("cassette", 170f, 930f, 130f, -12f));
            _recorder = new TapeRecorder();
            _recorder.RecPressed += OnRec;
            room.Add(At(_recorder, 1420f, 700f));
            return room;
        }

        // ---------- 책상 (책상 보기에서 아래에서 올라오는 층) ----------
        private VisualElement BuildDesk()
        {
            var desk = new VisualElement();
            Ui.Fill(desk);
            Texture2D top = RoomArt.Tex("desk_top");
            if (top != null) desk.style.backgroundImage = new StyleBackground(top);
            desk.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            BuildDocs(desk);
            BuildPaper(desk);
            BuildMiddle(desk);
            desk.Add(new RedString(() => _paper.SelectedItem, () => _docs.SelectedRow));
            BuildDeskRecorder(desk);
            desk.Add(BuildStampRow());
            desk.Add(At(Ui.Button("얼굴 보기", () => _cam.ToFace(), 22), 60f, 990f));
            return desk;
        }

        private void BuildDocs(VisualElement desk)
        {
            _docs = new DocumentPanel(_suspect, true);
            At(_docs, 80f, 110f, 640f).style.rotate = new Rotate(Angle.Degrees(-2f));
            RoomStyle.Paper(_docs, true);
            _docs.Add(RoomStyle.ApprovalStamp());
            _docs.Selected += OnDocPicked;
            desk.Add(_docs);
            if (Session.CurrentDay.detainRequestId == _suspect.id) desk.Add(DetainPin());
        }

        private void BuildPaper(VisualElement desk)
        {
            _paper = new TranscriptPaper();
            At(_paper, 1180f, 100f, 660f).style.rotate = new Rotate(Angle.Degrees(1.5f));
            RoomStyle.Paper(_paper, true);
            _paper.Selected += OnStatementPicked;
            _paper.ReplayRequested += OnReplay;
            desk.Add(_paper);
        }

        private void BuildMiddle(VisualElement desk)
        {
            _tray = new FactTray(Session);
            VisualElement trayBox = Ui.Box(Ui.WithAlpha(Color.black, 0.6f), 14);
            trayBox.Add(_tray);
            desk.Add(At(trayBox, 770f, 110f, 380f));
            if (!Session.CurrentDay.questionsEnabled || _suspect.questions.Length < 2) return;
            _questions = new QuestionCards(_suspect.questions);
            _questions.Chosen += OnQuestion;
            desk.Add(At(_questions, 770f, 600f, 380f));
        }

        /// <summary>책상 위 녹음기: 기록지 [다시 듣기]를 누르면 화면 이동 없이 여기서 음성만 다시 튼다.</summary>
        private void BuildDeskRecorder(VisualElement desk)
        {
            _deskRecorder = new TapeRecorder();
            _deskRecorder.RecButton.pickingMode = PickingMode.Ignore;   // 책상 녹음기는 재생 표시용
            _deskRecorder.style.scale = new Scale(new Vector3(0.8f, 0.8f, 1f));
            _deskRecorder.style.transformOrigin = new TransformOrigin(Length.Percent(100), Length.Percent(100));
            desk.Add(At(_deskRecorder, 1520f, 800f));
            _deskCaption = Ui.Text(string.Empty, 20, Ui.Fg, Ui.FontKind.Serif);
            _deskCaption.pickingMode = PickingMode.Ignore;
            _deskCaption.style.whiteSpace = WhiteSpace.Normal;
            _deskCaption.style.unityTextAlign = TextAnchor.MiddleRight;
            _deskCaption.style.backgroundColor = Ui.WithAlpha(Color.black, 0.7f);
            Ui.Pad(_deskCaption, 10);
            _deskCaption.style.display = DisplayStyle.None;
            desk.Add(At(_deskCaption, 990f, 880f, 520f));
        }

        private static VisualElement DetainPin()
        {
            VisualElement pin = Ui.Box(Ui.Hex("#efe9da"), 10);
            pin.style.borderLeftWidth = 6;
            pin.style.borderLeftColor = Ui.Red;
            pin.style.rotate = new Rotate(Angle.Degrees(4f));
            pin.Add(Ui.Text("상부 쪽지: 이 사람은 구금.", 16, Ui.Ink, Ui.FontKind.Mono));
            return At(pin, 480f, 80f);
        }

        // ---------- 화면 위 정보 (카메라와 상관없이 고정) ----------
        private void BuildHud()
        {
            var bar = new TopBar(Session);
            bar.style.position = Position.Absolute;
            bar.style.left = 0;
            bar.style.right = 0;
            bar.style.top = 0;
            Root.Add(bar);
            _faceHud = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Fill(_faceHud);
            _faceHud.Add(At(new InterrogationGauges(_iq), 40f, 84f));
            _faceHud.Add(BuildFaceControls());
            Root.Add(_faceHud);
            // 안내 문구는 화면에 띄우지 않는다 (상관 무전과 포스트잇이 대신함). 상태 기록용으로만 둔다.
            _prompt = Ui.Text(string.Empty, 18, Ui.FgDim, Ui.FontKind.Mono);
            // 자막 상자 없이 진술 띠에 대사를 띄운다 (같은 문장이 두 번 보이지 않게)
            _subtitle = new SubtitleBar { Redirect = _carousel.ShowSpoken };
        }

        /// <summary>시점이 바뀌기 시작하면 얼굴 화면 정보는 바로 숨긴다 (이동 중 겹쳐 보이지 않게).</summary>
        private void OnViewChanged(bool desk)
        {
            _faceHud.style.display = DisplayStyle.None;
            if (_radio != null) _radio.visible = false;
            _pointer?.Hide();
        }

        /// <summary>시점 이동이 끝나면 그 시점의 정보만 다시 보인다.</summary>
        private void OnViewSettled(bool desk)
        {
            _faceHud.style.display = desk ? DisplayStyle.None : DisplayStyle.Flex;
            if (_radio != null) _radio.visible = !desk;
            if (desk)
            {
                _paper.schedule.Execute(_paper.ScrollToEnd).StartingIn(30);
                CoachFire("deskOpen");
            }
            else if (_iq.Confessed) CoachFire("final");
        }
    }
}
