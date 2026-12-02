using Argus.Data;

namespace Argus.Core
{
    public enum ObjectionKind
    {
        Correct,
        NoContradiction,
        Unprovable,
        WrongEvidence
    }

    public readonly struct ObjectionResult
    {
        public readonly ObjectionKind Kind;
        public readonly string Message;

        public ObjectionResult(ObjectionKind kind, string message)
        {
            Kind = kind;
            Message = message;
        }

        public bool IsCorrect => Kind == ObjectionKind.Correct;
    }

    /// <summary>[이의] 판정. 진술과 근거 서류 한 쌍을 받아 결과를 돌려준다.</summary>
    public static class ObjectionJudge
    {
        public static ObjectionResult Judge(Statement statement, DocField evidence)
        {
            if (statement == null || evidence == null)
            {
                return new ObjectionResult(ObjectionKind.WrongEvidence, "진술과 근거 서류를 함께 짚어야 한다.");
            }
            if (statement.HasContradiction)
            {
                return statement.contradicts == evidence.key
                    ? new ObjectionResult(ObjectionKind.Correct, "모순 확인")
                    : new ObjectionResult(ObjectionKind.WrongEvidence, $"'{evidence.label}' 항목은 이 진술의 근거가 아니다.");
            }
            if (statement.unprovable)
            {
                return new ObjectionResult(ObjectionKind.Unprovable, "증명 불가. 서류로 확인할 수 없는 진술이다.");
            }
            return new ObjectionResult(ObjectionKind.NoContradiction, "모순 없음. 진술과 서류가 일치한다.");
        }
    }
}
