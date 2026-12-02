using System;
using Argus.Audio;
using Argus.Core;
using Argus.Data;
using Argus.UI.Room;
using Argus.UI.Widgets;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus.UI.Screens
{
    /// <summary>책상 보기 행동: 진술/서류 짚기, [이의], 무너짐과 다음 라운드, 질문 카드, 처분 도장과 암전 컷.</summary>
    public partial class DeskScreen
    {
        private Label _objectButton;
        private VisualElement _verdictRow;
        private Statement _pickedStatement;
        private DocField _pickedDoc;

        private VisualElement BuildStampRow()
        {
            VisualElement row = Ui.Row();
            At(row, 560f, 970f, 800f);
            row.style.justifyContent = Justify.Center;
            _objectButton = Ui.Button("[이의]", OnObject, 26);
            _objectButton.style.color = Ui.Red;
            _objectButton.style.height = 62;
            Ui.Border(_objectButton, 3, Ui.Red);
            RoomStyle.Metal(_objectButton);
            row.Add(_objectButton);
            _verdictRow = Ui.Row();
            row.Add(_verdictRow);
            AddVerdict("석방", Ui.Fg, Verdict.Release);
            AddVerdict("보호관찰", Ui.Fg, Verdict.Probation);
            AddVerdict("구금", Ui.Red, Verdict.Detain);
            return row;
        }

        private void AddVerdict(string label, Color accent, Verdict v)
        {
            var b = new HoldButton(label, accent, HoldSeconds, () => OnVerdict(v, label));
            b.style.marginLeft = 12;
            b.style.minWidth = 140;
            b.style.height = 62;
            RoomStyle.Metal(b);
            _verdictButtons.Add(b);
            _verdictRow.Add(b);
        }

        // ---------- 짚기 ----------
        private void OnStatementPicked(Statement s)
        {
            _pickedStatement = s;
            Sfx.Play(SfxId.Click, 0.6f);
        }

        private void OnDocPicked(DocField d)
        {
            _pickedDoc = d;
            Sfx.Play(SfxId.Click, 0.6f);
        }

        // ---------- [이의] ----------
        private void OnObject()
        {
            if (_decided || _busy) return;
            if (!_heard) { Hint("먼저 녹음기를 켜고 진술을 들어야 한다.", _objectButton); return; }
            if (_iq.ClammedUp) { Hint("입을 닫았다. 이제 처분만 남았다.", _objectButton); return; }
            if (_pickedStatement == null) { Hint("기록지에서 수상한 진술 한 줄을 고른다.", _paper); return; }
            if (_pickedDoc == null) { Hint("신원 기록에서 그 진술과 부딪히는 항목을 고른다.", _docs); return; }
            Statement st = _pickedStatement;
            DocField doc = _pickedDoc;
            ObjectionResult r = Session.Object(_suspect, st, doc);
            _paper.MarkJudged(st, r);
            _pickedStatement = null;
            _pickedDoc = null;
            _docs.ClearSelection();
            _iq.ApplyObjection(r.IsCorrect);
            if (r.IsCorrect) ObjectionHit(st, doc);
            else ObjectionMiss(r, doc);
        }

        private void ObjectionHit(Statement st, DocField doc)
        {
            _busy = true;
            _docs.MarkProven(st.contradicts);
            _tray.Refresh(true);
            _cam.ToFace();
            Anim.Delay(Root, 0.45f, () =>
            {
                _cam.Snap(1.42f);
                _cam.Shake(22f, 0.6f);
                _fx.Objection(() => _director.Player($"'{doc.label}'에는 {doc.value}(이)라고 적혀 있다.", () => Collapse(st)));
            });
        }

        /// <summary>무너짐: 피의자의 실토 -> 다음 라운드 또는 자백.</summary>
        private void Collapse(Statement st)
        {
            SayLine("r_" + st.id, st.react, st.reactTell, () =>
            {
                if (_iq.HasNextRound) { BeginNextRound(); return; }
                _prompt.text = "다 털었다. 서류 보기에서 처분 도장을 찍어라";
                SetActionsEnabled(false);
                CoachFire("final");
            });
        }

        private void BeginNextRound()
        {
            _docs.AddRows(_iq.NextRoundDocs);
            _iq.BeginNextRound();
            _paper.AddDivider($"라운드 {_iq.Round + 1}  -  새 서류, 새 진술");
            _carousel.ClearItems();
            _heard = false;
            StampFx.Toast(Root, "새 서류가 붙었다. 다시 듣는다.", Ui.Red, 2.4f);
            CoachFire("break");
            Anim.Delay(Root, 1.2f, () => PlayRound(_iq.CurrentStatements, 0));
        }

        private void ObjectionMiss(ObjectionResult r, DocField doc)
        {
            Sfx.Play(SfxId.Error);
            _fx.Miss();
            Anim.Shake(_docs);
            StampFx.Toast(Root, $"오심. {r.Message}  (상부 신임 -1, 인내심 -1)", Ui.FgDim, 3f);
            _cam.ToFace();
            _director.Player($"서류의 '{doc.label}' 항목을 봐라.", () =>
                SayLine("wrong", _suspect.wrongReact, _suspect.wrongTell, AfterMiss));
        }

        private void AfterMiss()
        {
            _director.Settle();
            if (!_iq.ClammedUp) return;
            SetActionsEnabled(false);
            _prompt.text = "피의자가 입을 닫았다. 처분만 남았다";
            StampFx.Toast(Root, "인내심이 바닥났다. 피의자가 입을 닫았다.", Ui.Red, 3f);
        }

        // ---------- 질문 ----------
        private void OnQuestion(int idx, Question q)
        {
            Session.Ask(_suspect, q);
            Sfx.Play(SfxId.Type);
            _tray.Refresh(true);
            _cam.ToFace();
            _director.Player(q.label, () =>
            {
                float secs = SayLine($"q{idx}", q.answer, q.tell, _director.Settle);
                _paper.AddAnswer(q.answer, secs);
            });
        }

        // ---------- 처분 ----------
        private void OnVerdict(Verdict v, string label)
        {
            if (_decided) return;
            _decided = true;
            _pointer?.Hide();
            _pointer = null;
            foreach (HoldButton b in _verdictButtons) b.SetLocked(true);
            _director.Silence();
            _recorder.Stop();
            Ambient.Shot("boom", 0.6f);
            StampFx.Stamp(_docs, label, v == Verdict.Detain ? Ui.Red : Ui.Ink, -8f, 46);
            Session.Decide(_suspect, v);
            Ambient.Tension(0f);
            Anim.Delay(Root, 0.9f, () => _fx.Cut(CutLine(v, label), 3.4f, AfterVerdict));
        }

        private string CutLine(Verdict v, string label)
        {
            string tail = v switch
            {
                Verdict.Release => "문이 열리고, 다시 닫혔다.",
                Verdict.Probation => "이름 하나가 명단에 올랐다.",
                _ => "철문이 닫혔다."
            };
            return $"{_suspect.name}   -   {label}\n\n{tail}";
        }

        private void AfterVerdict()
        {
            if (Session.ShouldOfferTemptation(_suspect))
            {
                TemptationModal.Show(Root, Session, Flow.ShowDesk);
                return;
            }
            Flow.ShowDesk();
        }
    }
}
