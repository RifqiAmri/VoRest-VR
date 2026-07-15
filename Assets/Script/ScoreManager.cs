using UnityEngine;
using UnityEngine.UI;

namespace Ursaanimation.CubicFarmAnimals
{
    /// <summary>
    /// Manages the hunting score (sheep killed count and points).
    /// Displays as a sticky HUD in the top-right corner of the screen.
    /// Auto-spawns at game start — no manual Inspector setup needed.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        private int sheepKilled = 0;
        private int totalPoints = 0;

        private Text uiText;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                SetupUI();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void SetupUI()
        {
            // === Canvas: Screen Space Overlay (always on top, always visible) ===
            GameObject canvasObj = new GameObject("ScoreHUD_Canvas");
            DontDestroyOnLoad(canvasObj);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 99; // Render on top of everything

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // === Panel background (semi-transparent dark box) ===
            GameObject panelObj = new GameObject("ScorePanel");
            panelObj.transform.SetParent(canvasObj.transform, false);

            RectTransform panelRect = panelObj.AddComponent<RectTransform>();
            // Anchor to top-right corner
            panelRect.anchorMin = new Vector2(1f, 1f);
            panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.pivot = new Vector2(1f, 1f);
            panelRect.anchoredPosition = new Vector2(-20f, -20f); // 20px from top-right edge
            panelRect.sizeDelta = new Vector2(220f, 80f);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0f, 0f, 0f, 0.55f);

            // === Score Text ===
            GameObject textObj = new GameObject("ScoreText");
            textObj.transform.SetParent(panelObj.transform, false);

            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);

            uiText = textObj.AddComponent<Text>();

            // CreateDynamicFontFromOSFont is the correct way to get a runtime font
            // that supports fontSize and fontStyle overrides.
            string[] installedFonts = Font.GetOSInstalledFontNames();
            string fontName = (installedFonts != null && installedFonts.Length > 0) ? installedFonts[0] : "Arial";
            uiText.font = Font.CreateDynamicFontFromOSFont(fontName, 24);

            uiText.fontSize = 24;
            uiText.fontStyle = FontStyle.Bold;
            uiText.color = Color.white;
            uiText.alignment = TextAnchor.MiddleCenter;
            uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
            uiText.verticalOverflow = VerticalWrapMode.Overflow;
            uiText.supportRichText = false;

            // Make sure text renders on top of the panel image
            textObj.transform.SetAsLastSibling();

            RefreshUI();
        }

        /// <summary>
        /// Call this when a sheep is killed.
        /// </summary>
        public void AddScore(int count, int points)
        {
            sheepKilled += count;
            totalPoints += points;
            RefreshUI();
            Debug.Log($"[ScoreManager] Sheep Killed: {sheepKilled}  |  Points: {totalPoints}");
        }

        private void RefreshUI()
        {
            if (uiText != null)
            {
                uiText.text = $"Killed: {sheepKilled}\nPoints: {totalPoints}";
            }
        }

        // Auto-spawn this manager on scene load — no prefab or scene setup needed.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoSpawn()
        {
            if (FindObjectOfType<ScoreManager>() == null)
            {
                new GameObject("ScoreManager").AddComponent<ScoreManager>();
            }
        }
    }
}
