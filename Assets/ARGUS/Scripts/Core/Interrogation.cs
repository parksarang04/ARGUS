using System;
using System.Collections.Generic;
using Argus.Data;

namespace Argus.Core
{
    public enum Stance { Pressure, Comfort }

    public enum PressOutcome
    {
        Shaken,     // 맞는 접근: 흔들림 (평정심 감소, 추궁 대사)
        Revealed,   // 충분히 흔들려서 숨은 진술이 나옴
        Deflected,  // 틀린 접근: 버팀 (평정심 회복)
        Silent      // 입을 닫음 (인내심 0) 또는 추궁할 거리가 없음
    }

    /// <summary>
    /// 피의자 한 명 심문의 진행 상태 (UI 없음).
    /// 평정심: 100 에서 시작. 맞는 접근으로 추궁하면 깎이고, 60 이하로 흔들려 있을 때 추궁하면 숨은 진술이 나온다.
    /// 인내심: 3. 틀린 [이의]마다 1 줄고, 0 이 되면 피의자가 입을 닫는다 (처분만 가능).
    /// 라운드: 모순을 깨면 무너지고 다음 라운드 진술이 시작된다. 마지막 라운드를 깨면 자백 상태.
    /// </summary>
    public class Interrogation
    {
        public const int MaxComposure = 100;
        public const int RevealThreshold = 60;
        public const int MaxPatience = 3;
        private const int PressHit = 20, CoerceHit = 35, Deflect = 10, SilenceHit = 15, WrongObjection = 15;
        private const int NextRoundComposure = 80;

        private readonly SuspectData _s;
        private readonly HashSet<string> _revealed = new HashSet<string>();

        public int Composure { get; private set; } = MaxComposure;
        public int Patience { get; private set; } = MaxPatience;
        public int Round { get; private set; }
        public bool RecorderOn { get; set; } = true;
        public bool SilenceUsed { get; private set; }
        public bool Confessed { get; private set; }
        public bool ClammedUp => Patience <= 0;
        public int RoundCount => 1 + (_s.rounds?.Length ?? 0);
        public bool HasNextRound => Round + 1 < RoundCount;

        public event Action Changed;

        public Interrogation(SuspectData suspect)
        {
            _s = suspect ?? throw new ArgumentNullException(nameof(suspect));
        }

        public Stance Weakness => string.Equals(_s.weakTo, "comfort", StringComparison.OrdinalIgnoreCase)
            ? Stance.Comfort : Stance.Pressure;

        public Statement[] CurrentStatements => Round == 0 ? _s.statements : _s.rounds[Round - 1].statements;
        private Statement[] CurrentHidden => Round == 0 ? _s.hidden : _s.rounds[Round - 1].hidden;
        public DocField[] NextRoundDocs => HasNextRound ? _s.rounds[Round].docs : Array.Empty<DocField>();

        /// <summary>추궁. 녹음기가 꺼져 있으면 강압이라 접근과 상관없이 크게 흔들린다.</summary>
        public PressOutcome Press(Statement st, Stance stance, out Statement revealed)
        {
            revealed = null;
            if (st == null || ClammedUp || Confessed) return PressOutcome.Silent;
            bool hit = !RecorderOn || stance == Weakness;
            if (!hit || !st.HasPress)
            {
                if (!hit) AddComposure(Deflect);
                return PressOutcome.Deflected;
            }
            AddComposure(RecorderOn ? -PressHit : -CoerceHit);
            revealed = TryReveal(st);
            return revealed != null ? PressOutcome.Revealed : PressOutcome.Shaken;
        }

        private Statement TryReveal(Statement st)
        {
            if (string.IsNullOrEmpty(st.reveal) || Composure > RevealThreshold || _revealed.Contains(st.reveal)) return null;
            foreach (Statement h in CurrentHidden ?? Array.Empty<Statement>())
            {
                if (h.id != st.reveal) continue;
                _revealed.Add(h.id);
                return h;
            }
            return null;
        }

        /// <summary>침묵 압박 (피의자당 1회).</summary>
        public bool UseSilence()
        {
            if (SilenceUsed || Confessed) return false;
            SilenceUsed = true;
            AddComposure(-SilenceHit);
            return true;
        }

        /// <summary>[이의] 결과 반영. 맞으면 라운드가 무너진다 (다음 라운드로 가거나 자백).</summary>
        public void ApplyObjection(bool correct)
        {
            if (!correct)
            {
                Patience = Math.Max(0, Patience - 1);
                AddComposure(WrongObjection);
                return;
            }
            Composure = 0;
            if (!HasNextRound) Confessed = true;
            Changed?.Invoke();
        }

        /// <summary>무너진 다음 라운드로 넘어간다.</summary>
        public void BeginNextRound()
        {
            if (!HasNextRound) return;
            Round++;
            Composure = NextRoundComposure;
            Changed?.Invoke();
        }

        private void AddComposure(int delta)
        {
            Composure = Math.Max(0, Math.Min(MaxComposure, Composure + delta));
            Changed?.Invoke();
        }
    }
}
