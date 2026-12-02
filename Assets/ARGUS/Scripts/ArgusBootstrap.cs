using System;
using Argus.Audio;
using Argus.Data;
using Argus.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Argus
{
    /// <summary>
    /// 씬 진입점. UIDocument를 만들고 게임 흐름을 시작한다.
    /// 메뉴 ARGUS > Setup Main Scene 이 이 컴포넌트가 붙은 씬을 만들어 준다.
    /// </summary>
    public class ArgusBootstrap : MonoBehaviour
    {
        [SerializeField] private PanelSettings panelSettings;
        [SerializeField] private string chapterResource = "Data/chapter1";

        private const string PanelResource = "UI/ArgusPanelSettings";

        private GameFlow _flow;

        private void Awake()
        {
            try
            {
                Ui.LoadFonts();
                gameObject.AddComponent<Sfx>();
                gameObject.AddComponent<VoicePlayer>();
                VisualElement root = CreateDocument();
                ChapterData chapter = ChapterLoader.Load(chapterResource);
                _flow = new GameFlow(root, chapter, gameObject);
                _flow.Boot();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ARGUS] 부트스트랩 실패: {e}");
            }
        }

        private VisualElement CreateDocument()
        {
            var go = new GameObject("ARGUS UI");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ResolvePanelSettings();
            go.SetActive(true);

            VisualElement root = doc.rootVisualElement;
            root.style.flexGrow = 1;
            root.style.backgroundColor = Ui.Bg;
            Ui.SetFont(root, Ui.FontKind.Sans);
            return root;
        }

        private PanelSettings ResolvePanelSettings()
        {
            if (panelSettings != null) return panelSettings;
            PanelSettings fromResources = Resources.Load<PanelSettings>(PanelResource);
            return fromResources != null ? fromResources : CreateRuntimePanelSettings();
        }

        private static PanelSettings CreateRuntimePanelSettings()
        {
            Debug.LogWarning("[ARGUS] PanelSettings 없음. 런타임 기본값으로 생성 (메뉴 ARGUS > Setup Main Scene 권장)");
            PanelSettings ps = ScriptableObject.CreateInstance<PanelSettings>();
            ApplyDefaults(ps);
            return ps;
        }

        public static void ApplyDefaults(PanelSettings ps)
        {
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
        }
    }
}
