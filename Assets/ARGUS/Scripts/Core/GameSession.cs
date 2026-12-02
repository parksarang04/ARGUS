using System;
using System.Collections.Generic;
using Argus.Data;

namespace Argus.Core
{
    /// <summary>
    /// 규칙 적용 계층. UI는 이 클래스만 호출하고 GameState를 직접 바꾸지 않는다.
    /// </summary>
    public class GameSession
    {
        public readonly ChapterData Chapter;
        public readonly GameState State = new GameState();

        public event Action StateChanged;

        public GameSession(ChapterData chapter)
        {
            Chapter = chapter ?? throw new ArgumentNullException(nameof(chapter));
        }

        public DayData CurrentDay => Chapter.days[State.DayIndex];
        public bool HasNextDay => State.DayIndex + 1 < Chapter.days.Length;

        public SuspectData CurrentSuspect
        {
            get
            {
                SuspectData[] list = CurrentDay.suspects;
                return State.SuspectIndex < list.Length ? list[State.SuspectIndex] : null;
            }
        }

        public void StartDay(int dayIndex)
        {
            if (dayIndex < 0 || dayIndex >= Chapter.days.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(dayIndex));
            }
            State.BeginDay(dayIndex);
            StateChanged?.Invoke();
        }

        public ObjectionResult Object(SuspectData suspect, Statement statement, DocField evidence)
        {
            ObjectionResult r = ObjectionJudge.Judge(statement, evidence);
            if (r.IsCorrect)
            {
                State.ProvenSuspects.Add(suspect.id);
                AddFact(statement.fact, $"{CurrentDay.day}일차 이의", suspect.id, false);
            }
            else
            {
                State.Today.Misjudged++;
                State.MisjudgeTotal++;
                State.AddTrust(-1);
            }
            StateChanged?.Invoke();
            return r;
        }

        /// <summary>추궁으로 얻은 말. 서류로 확인되지 않았으니 미확인 사실 카드로 남긴다.</summary>
        public void PressFact(SuspectData suspect, Statement st)
        {
            if (st == null || string.IsNullOrEmpty(st.pressFact)) return;
            AddFact(st.pressFact, $"{CurrentDay.day}일차 추궁", suspect.id, true);
            StateChanged?.Invoke();
        }

        /// <summary>녹음기를 끄고 강압 추궁. 기록엔 안 남지만 감찰 기록이 쌓인다.</summary>
        public void Coerce()
        {
            State.Inspection++;
            StateChanged?.Invoke();
        }

        public void Ask(SuspectData suspect, Question q)
        {
            if (q == null) return;
            AddFact(q.fact, $"{CurrentDay.day}일차 질문", suspect.id, q.unverified);
            StateChanged?.Invoke();
        }

        public void Decide(SuspectData suspect, Verdict verdict)
        {
            State.Verdicts[suspect.id] = verdict;
            State.Today.Processed++;
            if (verdict == Verdict.Detain && !State.ProvenSuspects.Contains(suspect.id))
            {
                State.Inspection++; // 근거 없는 구금은 감찰 기록 (GDD 1.8)
            }
            if (verdict == Verdict.Detain && CurrentDay.detainRequestId == suspect.id)
            {
                State.Today.DetainRequestMet = true;
            }
            State.PendingAftermath.Add(AftermathLine(suspect, verdict));
            State.SuspectIndex++;
            StateChanged?.Invoke();
        }

        public void ResolveTemptation(bool take, int tickets)
        {
            State.Today.TemptationResolved = true;
            if (take)
            {
                State.Today.BribeTickets += tickets;
                State.Inspection++;
            }
            StateChanged?.Invoke();
        }

        public DaySettlement Settle() => RationLedger.Settle(State, CurrentDay);

        public void CloseDay(DaySettlement s, bool[] paid, out List<string> familyLines)
        {
            State.AddTrust(State.Today.Processed >= CurrentDay.quota ? 1 : -1);
            familyLines = RationLedger.ApplyExpenses(State, s, paid);
            State.Today.Closed = true;
            StateChanged?.Invoke();
        }

        /// <summary>화면 상단 배급표. 정산 전에는 오늘 예상치, 정산 뒤에는 남은 이월분.</summary>
        public int ProjectedRations()
        {
            if (State.Today.Closed) return State.RationWallet;
            DaySettlement s = Settle();
            return s.Total;
        }

        public bool ShouldOfferTemptation(SuspectData justDecided)
        {
            TemptationData t = CurrentDay.temptation;
            return t != null && t.IsValid && !State.Today.TemptationResolved
                   && justDecided != null && justDecided.id == t.afterSuspectId;
        }

        private void AddFact(string text, string source, string suspectId, bool unverified)
        {
            if (string.IsNullOrEmpty(text)) return;
            State.Facts.Add(new FactCard { Text = text, Source = source, SuspectId = suspectId, Unverified = unverified });
        }

        private static string AftermathLine(SuspectData s, Verdict v)
        {
            string line = v switch
            {
                Verdict.Release => s.aftermath.release,
                Verdict.Probation => s.aftermath.probation,
                _ => s.aftermath.detain
            };
            return string.IsNullOrEmpty(line) ? $"{s.name}에 대한 후속 보고는 없다." : line;
        }
    }
}
