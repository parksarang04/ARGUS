using System;

namespace Argus.Data
{
    /// <summary>한 장(Chapter)의 전체 데이터. Resources/Data/*.json 에서 JsonUtility로 읽는다.</summary>
    [Serializable]
    public class ChapterData
    {
        public string id;
        public string title;
        public DayData[] days;

        /// <summary>오프닝 컷신 내레이션 (음성: Resources/Voice/narrator/{key}).</summary>
        public SpokenLine[] opening;
    }

    /// <summary>
    /// 음성이 붙는 대사 한 줄. text = 한국어 자막, en = 영어 음성 대본.
    /// headline = 화면 가운데 크게 띄울 문구 ({ } 로 감싼 부분은 붉은 글씨), rule = 같이 띄울 오늘의 규칙 번호 (-1 = 없음).
    /// </summary>
    [Serializable]
    public class SpokenLine
    {
        public string key;
        public string speaker;
        public string text;
        public string en;
        public string headline;
        public int rule = -1;
        public string on;   // 취조실 상관 무전: 이 대사를 띄울 사건 (enter, recorded, stance, reveal, desk, break, final, recorderOff)
    }

    /// <summary>
    /// 심문 2라운드 이상. 앞 라운드의 모순을 깨면 피의자가 무너지고, 새 서류가 붙고, 새 진술이 시작된다.
    /// </summary>
    [Serializable]
    public class RoundData
    {
        public DocField[] docs;          // 이 라운드에 새로 붙는 서류 항목
        public Statement[] statements;   // 이 라운드 진술 (녹음기로 다시 듣는다)
        public Statement[] hidden;       // 추궁해야 나오는 숨은 진술
    }

    /// <summary>하루 단위 심사 데이터.</summary>
    [Serializable]
    public class DayData
    {
        public int day;
        public string date;
        public int quota;
        public bool questionsEnabled;
        public string detainRequestId;
        public string detainRequestNote;
        public string briefing;
        public string[] rules;
        public string cutscene;
        public SpokenLine[] dialogue;   // 아침 상관 브리핑 (음성: Resources/Voice/supervisor/{key})
        public TemptationData temptation;
        public SuspectData[] suspects;

        public bool HasDetainRequest => !string.IsNullOrEmpty(detainRequestId);
        public bool HasCutscene => !string.IsNullOrEmpty(cutscene);
        public bool HasDialogue => dialogue != null && dialogue.Length > 0;
    }

    /// <summary>유혹 이벤트 (뇌물 배급표 등).</summary>
    [Serializable]
    public class TemptationData
    {
        public string afterSuspectId;
        public string text;
        public string note;
        public int tickets;

        public bool IsValid => !string.IsNullOrEmpty(afterSuspectId) && tickets > 0;
    }

    /// <summary>피의자 한 명의 서류, 진술, 질문, 후일담.</summary>
    [Serializable]
    public class SuspectData
    {
        public string id;
        public string name;
        public int age;
        public string job;
        public string reason;
        public bool core;
        public DocField[] docs;
        public Statement[] statements;
        public Question[] questions;
        public Aftermath aftermath;

        // 취조실 연출 (음성, 입/눈 위치, 심리 신호)
        public string gender;
        public string voice;
        public string idleTell;
        public string wrongReact;
        public string wrongReactEn;
        public string wrongTell;
        public RigData rig;

        // 침묵 압박: 말없이 노려보면 한 번 터져 나오는 대사 (음성 키 "p")
        public string pressure;
        public string pressureEn;
        public string pressureTell;

        // 심문 루프: 통하는 접근(pressure = 압박, comfort = 회유), 접근이 틀렸을 때 버티는 대사(음성 키 "deflect"),
        // 1라운드 숨은 진술, 2라운드 이후
        public string weakTo;
        public string deflect;
        public string deflectEn;
        public Statement[] hidden;
        public RoundData[] rounds;

        public DocField FindDoc(string key)
        {
            if (docs == null) return null;
            foreach (DocField d in docs)
            {
                if (d.key == key) return d;
            }
            return null;
        }
    }

    [Serializable]
    public class DocField
    {
        public string key;
        public string label;
        public string value;
    }

    /// <summary>
    /// 진술. contradicts 가 비어 있지 않으면 해당 서류 항목과 모순된다.
    /// unprovable 이 true 면 서류로 참/거짓을 확인할 수 없는 함정 진술이다.
    /// </summary>
    [Serializable]
    public class Statement
    {
        public string id;
        public string text;
        public string contradicts;
        public bool unprovable;
        public string fact;
        public string en;
        public string tell;
        public string react;
        public string reactEn;
        public string reactTell;

        // 추궁: 맞는 접근으로 흔들면 나오는 대사(음성 키 "x_{id}"), 숨은 진술을 여는 id, 얻는 사실(미확인)
        public string press;
        public string pressEn;
        public string pressTell;
        public string reveal;
        public string pressFact;

        public bool HasPress => !string.IsNullOrEmpty(press);
        public bool HasContradiction => !string.IsNullOrEmpty(contradicts);
    }

    [Serializable]
    public class Question
    {
        public string label;
        public string answer;
        public string fact;
        public bool unverified;
        public string answerEn;
        public string tell;
    }

    /// <summary>배경을 딴 초상(1024px) 기준 입과 눈 좌표.</summary>
    [Serializable]
    public class RigData
    {
        public const float ImageSize = 1024f;
        public float mx, my, mw, chin, elx, ely, erx, ery;

        public bool IsValid => mw > 0f && chin > my;
    }

    [Serializable]
    public class Aftermath
    {
        public string release;
        public string probation;
        public string detain;
    }
}
