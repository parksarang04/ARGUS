using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Argus.EditorTools
{
    /// <summary>메뉴 한 번으로 메인 씬, PanelSettings, 빌드 설정을 만든다.</summary>
    public static class ArgusSceneSetup
    {
        private const string Root = "Assets/ARGUS";
        private const string ScenePath = Root + "/Scenes/Main.unity";
        private const string PanelPath = Root + "/Resources/UI/ArgusPanelSettings.asset";
        private const string OldPanelPath = Root + "/UI/ArgusPanelSettings.asset";
        private const string ThemePath = Root + "/UI/ArgusTheme.tss";

        [MenuItem("ARGUS/Setup Main Scene")]
        public static void Setup()
        {
            try
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                PanelSettings panel = EnsurePanelSettings();
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                CreateCamera();
                CreateBootstrap(panel);
                EnsureFolder(Root + "/Scenes");
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddToBuild(ScenePath);
                Debug.Log($"[ARGUS] 메인 씬 생성 완료: {ScenePath}. Play 를 누르면 시작한다.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[ARGUS] 씬 세팅 실패: {e}");
            }
        }

        private static PanelSettings EnsurePanelSettings()
        {
            EnsureFolder(Root + "/Resources/UI");
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(OldPanelPath) != null
                && AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath) == null)
            {
                string err = AssetDatabase.MoveAsset(OldPanelPath, PanelPath);
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning($"[ARGUS] PanelSettings 이동 실패: {err}");
            }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            ArgusBootstrap.ApplyDefaults(panel);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme != null) panel.themeStyleSheet = theme;
            else Debug.LogWarning($"[ARGUS] 테마 파일 없음: {ThemePath}");
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
            return panel;
        }

        private static void CreateCamera()
        {
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            Camera c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Color.black;
            cam.AddComponent<AudioListener>();
        }

        private static void CreateBootstrap(PanelSettings panel)
        {
            var go = new GameObject("ARGUS");
            ArgusBootstrap boot = go.AddComponent<ArgusBootstrap>();
            var so = new SerializedObject(boot);
            SerializedProperty prop = so.FindProperty("panelSettings");
            if (prop == null)
            {
                Debug.LogError("[ARGUS] ArgusBootstrap.panelSettings 필드를 찾지 못함");
                return;
            }
            prop.objectReferenceValue = panel;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boot);
        }

        private static void AddToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
