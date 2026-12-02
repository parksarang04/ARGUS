using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace Argus.EditorTools
{
    /// <summary>
    /// 메뉴 ARGUS/Generate Voices (ElevenLabs): 감정 태그가 붙은 대본으로 ElevenLabs 음성을 받아
    /// Resources/Voice/{id}/{key}.wav 를 덮어쓴다.
    /// 필요한 파일 (둘 다 직접 만든다, 깃에 올리지 말 것):
    ///   UserSecrets/elevenlabs_key.txt   - API 키 한 줄 (프로젝트 폴더 바로 아래, Assets 밖)
    ///   UserSecrets/eleven_voices.json   - {"voices":[{"id":"anel","voiceId":"..."}, ...]}
    /// 대본: Assets/ARGUS/EditorData/voice_script.json
    /// </summary>
    public static class VoiceGenerator
    {
        private const string KeyPath = "UserSecrets/elevenlabs_key.txt";
        private const string VoicesPath = "UserSecrets/eleven_voices.json";
        private const string ScriptPath = "Assets/ARGUS/EditorData/voice_script.json";
        private const string OutFolder = "Assets/ARGUS/Resources/Voice";
        private const string Endpoint = "https://api.elevenlabs.io/v1/text-to-speech/";

        [Serializable] private class Line { public string id; public string key; public string text; }
        [Serializable] private class Script { public string model; public string format; public Line[] lines; }
        [Serializable] private class VoiceEntry { public string id; public string voiceId; }
        [Serializable] private class VoiceMap { public VoiceEntry[] voices; }
        [Serializable] private class Settings { public float stability = 0.3f; public float similarity_boost = 0.75f; public float style = 0.4f; }
        [Serializable] private class Body { public string text; public string model_id; public Settings voice_settings = new Settings(); }

        private static Queue<Line> _queue;
        private static Script _script;
        private static Dictionary<string, string> _voices;
        private static string _key;
        private static UnityWebRequest _current;
        private static Line _currentLine;
        private static int _done, _failed, _total;

        [MenuItem("ARGUS/Generate Voices (ElevenLabs)")]
        public static void Generate()
        {
            try
            {
                if (_current != null) { Debug.LogWarning("[Voice] 이미 생성 중이다."); return; }
                if (!LoadInputs()) return;
                _queue = new Queue<Line>(_script.lines);
                _done = _failed = 0;
                _total = _queue.Count;
                EditorApplication.update += Pump;
                Debug.Log($"[Voice] {_total}줄 생성 시작 ({_script.model}, {_script.format})");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Finish();
            }
        }

        private static bool LoadInputs()
        {
            if (!File.Exists(KeyPath)) { Debug.LogError($"[Voice] {KeyPath} 가 없다. API 키를 한 줄로 저장해라."); return false; }
            if (!File.Exists(VoicesPath)) { Debug.LogError($"[Voice] {VoicesPath} 가 없다."); return false; }
            if (!File.Exists(ScriptPath)) { Debug.LogError($"[Voice] {ScriptPath} 가 없다."); return false; }
            _key = File.ReadAllText(KeyPath).Trim();
            _script = JsonUtility.FromJson<Script>(File.ReadAllText(ScriptPath));
            VoiceMap map = JsonUtility.FromJson<VoiceMap>(File.ReadAllText(VoicesPath));
            _voices = new Dictionary<string, string>();
            foreach (VoiceEntry v in map.voices ?? Array.Empty<VoiceEntry>())
            {
                if (!string.IsNullOrEmpty(v.voiceId)) _voices[v.id] = v.voiceId.Trim();
            }
            bool ok = !string.IsNullOrEmpty(_key) && _script?.lines != null && _voices.Count > 0;
            if (!ok) Debug.LogError("[Voice] 키, 대본, 목소리 목록 중 비어 있는 것이 있다.");
            return ok;
        }

        private static void Pump()
        {
            try
            {
                if (_current != null)
                {
                    if (!_current.isDone) return;
                    Collect();
                }
                if (_queue.Count == 0) { Finish(); return; }
                Send(_queue.Dequeue());
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Finish();
            }
        }

        private static void Send(Line line)
        {
            _currentLine = line;
            if (!_voices.TryGetValue(line.id, out string voiceId))
            {
                Debug.LogWarning($"[Voice] {line.id} 의 voiceId 가 없어 건너뜀");
                _failed++;
                return;
            }
            var body = new Body { text = line.text, model_id = _script.model };
            string url = $"{Endpoint}{voiceId}?output_format={_script.format}";
            _current = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            _current.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            _current.downloadHandler = new DownloadHandlerBuffer();
            _current.SetRequestHeader("Content-Type", "application/json");
            _current.SetRequestHeader("xi-api-key", _key);
            _current.SendWebRequest();
            EditorUtility.DisplayProgressBar("ElevenLabs", $"{line.id}/{line.key}", (_done + _failed) / (float)_total);
        }

        private static void Collect()
        {
            UnityWebRequest req = _current;
            _current = null;
            try
            {
                if (req.result != UnityWebRequest.Result.Success)
                {
                    _failed++;
                    Debug.LogError($"[Voice] {_currentLine.id}/{_currentLine.key} 실패: {req.responseCode} {req.downloadHandler?.text}");
                    return;
                }
                string dir = Path.Combine(OutFolder, _currentLine.id);
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, $"{_currentLine.key}.wav"), req.downloadHandler.data);
                _done++;
            }
            finally
            {
                req.Dispose();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Pump;
            EditorUtility.ClearProgressBar();
            _current?.Dispose();
            _current = null;
            AssetDatabase.Refresh();
            Debug.Log($"[Voice] 끝. 성공 {_done}, 실패 {_failed} / {_total}");
        }
    }
}
