using System;
using UnityEngine;

namespace Argus.Data
{
    /// <summary>Resources 폴더의 JSON을 ChapterData로 읽는다.</summary>
    public static class ChapterLoader
    {
        public static ChapterData Load(string resourcePath)
        {
            try
            {
                TextAsset asset = Resources.Load<TextAsset>(resourcePath);
                if (asset == null)
                {
                    Debug.LogError($"[ARGUS] 장 데이터를 찾을 수 없음: Resources/{resourcePath}");
                    return null;
                }
                ChapterData data = JsonUtility.FromJson<ChapterData>(asset.text);
                return Validate(data, resourcePath) ? data : null;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ARGUS] 장 데이터 파싱 실패 ({resourcePath}): {e.Message}");
                return null;
            }
        }

        private static bool Validate(ChapterData data, string path)
        {
            if (data == null || data.days == null || data.days.Length == 0)
            {
                Debug.LogError($"[ARGUS] 장 데이터가 비어 있음: {path}");
                return false;
            }
            foreach (DayData day in data.days)
            {
                if (day.suspects == null) day.suspects = Array.Empty<SuspectData>();
                if (day.rules == null) day.rules = Array.Empty<string>();
                foreach (SuspectData s in day.suspects) ValidateSuspect(s, day.day);
            }
            return true;
        }

        private static void ValidateSuspect(SuspectData s, int day)
        {
            if (s.docs == null) s.docs = Array.Empty<DocField>();
            if (s.statements == null) s.statements = Array.Empty<Statement>();
            if (s.questions == null) s.questions = Array.Empty<Question>();
            if (s.aftermath == null) s.aftermath = new Aftermath();
            if (s.hidden == null) s.hidden = Array.Empty<Statement>();
            if (s.rounds == null) s.rounds = Array.Empty<RoundData>();
            foreach (RoundData r in s.rounds)
            {
                if (r.docs == null) r.docs = Array.Empty<DocField>();
                if (r.statements == null) r.statements = Array.Empty<Statement>();
                if (r.hidden == null) r.hidden = Array.Empty<Statement>();
            }
            foreach (Statement st in s.statements)
            {
                if (st.HasContradiction && s.FindDoc(st.contradicts) == null)
                {
                    Debug.LogWarning($"[ARGUS] {day}일차 {s.id}.{st.id}: 근거 서류 '{st.contradicts}' 없음");
                }
            }
        }
    }
}
