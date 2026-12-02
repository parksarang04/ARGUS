namespace Argus.UI.Puppet
{
    /// <summary>
    /// 심리 신호(텔). 진술할 때나 추궁당할 때 인물이 보이는 비언어 반응.
    /// 신호가 항상 거짓말을 뜻하지는 않는다 (숨기는 사정, 긴장, 혼동도 같은 신호를 낸다).
    /// </summary>
    public enum TellKind
    {
        None,
        EyesAway,   // 시선 회피: 눈동자가 옆아래로 빠진다
        EyesDart,   // 시선 흔들림: 눈동자가 이리저리 튄다
        StareBack,  // 똑바로 노려봄: 시선 고정, 몸을 앞으로
        LipBite,    // 입술 앙 다묾: 입이 거의 안 열린다
        HeadDown,   // 고개 숙임
        Sweat,      // 식은땀
        BreathFast, // 숨이 가빠짐
        Fidget      // 몸을 들썩임
    }

    public static class TellParser
    {
        public static TellKind Parse(string s)
        {
            switch ((s ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "eyesaway": return TellKind.EyesAway;
                case "eyesdart": return TellKind.EyesDart;
                case "stareback": return TellKind.StareBack;
                case "lipbite": return TellKind.LipBite;
                case "headdown": return TellKind.HeadDown;
                case "sweat": return TellKind.Sweat;
                case "breathfast": return TellKind.BreathFast;
                case "fidget": return TellKind.Fidget;
                default: return TellKind.None;
            }
        }
    }
}
