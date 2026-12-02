using System.Collections.Generic;

namespace Argus.Core
{
    public enum Verdict
    {
        Release,
        Probation,
        Detain
    }

    public enum FamilyStage
    {
        Stable,
        Uneasy,
        Danger
    }

    /// <summary>보고서 재료가 되는 사실 카드.</summary>
    public class FactCard
    {
        public string Text;
        public string Source;
        public string SuspectId;
        public bool Unverified;
    }

    /// <summary>
    /// 한 판의 진행 상태. 화면에 보이는 값은 상부 신임과 배급표뿐이고,
    /// 감찰 기록과 가족 상태 등은 숨은 값으로 엔딩 계산에 쓴다.
    /// </summary>
    public class GameState
    {
        public const int TrustMin = 0;
        public const int TrustMax = 10;

        public int DayIndex;
        public int SuspectIndex;
        public int LastBriefingDay = -1;   // 아침 상관 브리핑을 이미 본 날 (다시 아침 화면에 와도 반복하지 않음)
        public int Trust = 5;
        public int RationWallet;
        public int Inspection;
        public int Deficit;
        public int MisjudgeTotal;
        public FamilyStage Family = FamilyStage.Stable;

        public readonly List<FactCard> Facts = new List<FactCard>();
        public readonly Dictionary<string, Verdict> Verdicts = new Dictionary<string, Verdict>();
        public readonly HashSet<string> ProvenSuspects = new HashSet<string>();
        public readonly List<string> PendingAftermath = new List<string>();

        public DayStats Today = new DayStats();

        public void AddTrust(int delta)
        {
            Trust = Clamp(Trust + delta, TrustMin, TrustMax);
        }

        public void BeginDay(int dayIndex)
        {
            DayIndex = dayIndex;
            SuspectIndex = 0;
            Today = new DayStats();
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            return v > max ? max : v;
        }
    }

    /// <summary>하루 동안만 쓰는 집계값.</summary>
    public class DayStats
    {
        public int Processed;
        public int Misjudged;
        public int BribeTickets;
        public bool DetainRequestMet;
        public bool TemptationResolved;
        public bool Closed;
    }
}
