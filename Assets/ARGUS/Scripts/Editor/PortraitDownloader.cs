using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace Argus.EditorTools
{
    /// <summary>
    /// Figma AI로 만든 피의자 초상을 내려받아 Resources/Portraits/{id}.png 로 저장한다.
    /// 주소 목록: Assets/ARGUS/EditorData/portrait_urls.json (Figma 이미지 주소는 생성 후 7일간 유효).
    /// </summary>
    public static class PortraitDownloader
    {
        private const string ManifestPath = "Assets/ARGUS/EditorData/portrait_urls.json";
        private const string OutFolder = "Assets/ARGUS/Resources/Portraits";
        private const int TimeoutSec = 60;

        [Serializable]
        private class Manifest
        {
            public Entry[] portraits;
        }

        [Serializable]
        private class Entry
        {
            public string id;
            public string url;
        }

        [MenuItem("ARGUS/Download Portraits (Figma)")]
        public static void DownloadAll()
        {
            Manifest m = LoadManifest();
            if (m == null) return;
            Directory.CreateDirectory(OutFolder);
            int ok = 0;
            try
            {
                for (int i = 0; i < m.portraits.Length; i++)
                {
                    Entry e = m.portraits[i];
                    EditorUtility.DisplayProgressBar("ARGUS", $"초상 내려받는 중: {e.id}", (float)i / m.portraits.Length);
                    if (Download(e)) ok++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.Refresh();
            ApplyImportSettings(m);
            Debug.Log($"[ARGUS] 초상 {ok}/{m.portraits.Length}장 저장 완료: {OutFolder}");
        }

        private static Manifest LoadManifest()
        {
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
                if (asset == null) throw new FileNotFoundException(ManifestPath);
                Manifest m = JsonUtility.FromJson<Manifest>(asset.text);
                if (m?.portraits == null || m.portraits.Length == 0) throw new InvalidDataException("목록이 비어 있음");
                return m;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ARGUS] 초상 목록 읽기 실패: {ex.Message}");
                return null;
            }
        }

        private static bool Download(Entry e)
        {
            using (UnityWebRequest req = UnityWebRequest.Get(e.url))
            {
                req.timeout = TimeoutSec;
                UnityWebRequestAsyncOperation op = req.SendWebRequest();
                while (!op.isDone) System.Threading.Thread.Sleep(30);
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[ARGUS] {e.id} 다운로드 실패 ({req.responseCode}): {req.error}. 주소가 만료됐을 수 있음");
                    return false;
                }
                try
                {
                    File.WriteAllBytes(Path.Combine(OutFolder, $"{e.id}.png"), req.downloadHandler.data);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ARGUS] {e.id} 저장 실패: {ex.Message}");
                    return false;
                }
            }
        }

        private static void ApplyImportSettings(Manifest m)
        {
            foreach (Entry e in m.portraits)
            {
                string path = $"{OutFolder}/{e.id}.png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                ti.textureType = TextureImporterType.Default;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
        }
    }
}
