using System.Collections.Generic;
using Argus.Data;

namespace Argus.Core
{
    public class ExpenseItem
    {
        public string Name;
        public int Cost;
        public string UnpaidLine;
    }

    /// <summary>하루 끝 배급표 수입 내역.</summary>
    public class DaySettlement
    {
        public int Carry;
        public int Base;
        public int QuotaBonus;
        public int DetainBonus;
        public int MisjudgePenalty;
        public int Bribe;

        public int Total
        {
            get
            {
                int t = Carry + Base + QuotaBonus + DetainBonus + Bribe - MisjudgePenalty;
                return t < 0 ? 0 : t;
            }
        }
    }

    /// <summary>
    /// 배급표 경제 (GDD 4.1~4.6). 필요량 8장 = 식량 3, 난방 2, 노라 약 1, 기타 2.
    /// 못 낸 항목의 비용은 누적 부족분이 되고, -6 / -12에서 가족 상태가 한 단계씩 나빠진다.
    /// </summary>
    public static class RationLedger
    {
        public const int BaseIncome = 6;
        public const int UneasyAt = 6;
        public const int DangerAt = 12;
        public const int RecoverPerFullDay = 3; // [확인 필요] 회복 규칙은 GDD 4.6 초안 기준 임시값

        public static readonly ExpenseItem[] Expenses =
        {
            new ExpenseItem { Name = "식량", Cost = 3, UnpaidLine = "유타가 자기 몫을 덜어 노라에게 주었다." },
            new ExpenseItem { Name = "난방", Cost = 2, UnpaidLine = "집이 추웠다. 노라는 외투를 입고 잤다." },
            new ExpenseItem { Name = "노라의 약", Cost = 1, UnpaidLine = "노라가 밤새 기침했다." },
            new ExpenseItem { Name = "기타 생필품", Cost = 2, UnpaidLine = "비누와 등유가 떨어졌다." }
        };

        public static DaySettlement Settle(GameState state, DayData day)
        {
            DayStats t = state.Today;
            return new DaySettlement
            {
                Carry = state.RationWallet,
                Base = BaseIncome,
                QuotaBonus = t.Processed >= day.quota ? 1 : 0,
                DetainBonus = day.HasDetainRequest && t.DetainRequestMet ? 1 : 0,
                MisjudgePenalty = t.Misjudged,
                Bribe = t.BribeTickets
            };
        }

        /// <summary>지출을 반영하고 가족 상태 문장 목록을 돌려준다.</summary>
        public static List<string> ApplyExpenses(GameState state, DaySettlement settlement, bool[] paid)
        {
            var lines = new List<string>();
            int spent = 0;
            int unpaid = 0;
            for (int i = 0; i < Expenses.Length; i++)
            {
                bool isPaid = paid != null && i < paid.Length && paid[i];
                if (isPaid) spent += Expenses[i].Cost;
                else
                {
                    unpaid += Expenses[i].Cost;
                    lines.Add(Expenses[i].UnpaidLine);
                }
            }
            state.RationWallet = settlement.Total - spent < 0 ? 0 : settlement.Total - spent;
            UpdateDeficit(state, unpaid);
            return lines;
        }

        public static int CostOf(bool[] paid)
        {
            int sum = 0;
            for (int i = 0; i < Expenses.Length && paid != null && i < paid.Length; i++)
            {
                if (paid[i]) sum += Expenses[i].Cost;
            }
            return sum;
        }

        private static void UpdateDeficit(GameState state, int unpaid)
        {
            if (unpaid > 0) state.Deficit += unpaid;
            else state.Deficit = state.Deficit - RecoverPerFullDay < 0 ? 0 : state.Deficit - RecoverPerFullDay;

            if (state.Deficit >= DangerAt) state.Family = FamilyStage.Danger;
            else if (state.Deficit >= UneasyAt) state.Family = FamilyStage.Uneasy;
            else state.Family = FamilyStage.Stable;
        }
    }
}
