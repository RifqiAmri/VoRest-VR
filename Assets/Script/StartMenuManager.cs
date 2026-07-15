using UnityEngine;
using UnityEngine.UI;

namespace Ursaanimation.CubicFarmAnimals
{
    /// <summary>
    /// Displays a WorldSpace start menu panel floating in front of the player.
    /// Pull the trigger to dismiss it and begin the hunt.
    /// Auto-spawns at game start — no Inspector setup needed.
    /// </summary>
    public class StartMenuManager : MonoBehaviour
    {
        public static StartMenuManager Instance { get; private set; }

        public bool IsGameStarted { get; private set; } = false;

        private GameObject menuPanel;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        void Start()
        {
            // Build UI in Start so Camera.main is guaranteed to be ready
            BuildStartMenu();
        }

        private void BuildStartMenu()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[StartMenuManager] Main Camera not found.");
                return;
            }

            // === Root panel: WorldSpace canvas child of the camera ===
            GameObject canvasObj = new GameObject("StartMenuCanvas");
            canvasObj.transform.SetParent(cam.transform);
            // Place 2.5m in front, centered
            canvasObj.transform.localPosition = new Vector3(0f, 0f, 2.5f);
            canvasObj.transform.localRotation = Quaternion.identity;
            // Scale: 1 unit = 1 meter in world, canvas is 600x400 px → ~60x40cm
            canvasObj.transform.localScale = Vector3.one * 0.001f;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;

            canvasObj.AddComponent<GraphicRaycaster>();

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(700f, 420f);

            menuPanel = canvasObj;

            // === Background panel (stretch to fill canvas) ===
            GameObject bg = CreatePanel(canvasObj.transform, "BG",
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.05f, 0.15f, 0.92f));

            // === Title text: "VR HUNTING" ===
            CreateText(bg.transform, "Title",
                new Vector2(0f, 100f), new Vector2(640f, 120f),
                "VR HUNTING", 80, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter);

            // === Divider line ===
            GameObject divider = CreatePanel(bg.transform, "Divider",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(580f, 3f),
                new Color(0.5f, 0.8f, 1f, 0.6f));

            // === Subtitle ===
            CreateText(bg.transform, "Subtitle",
                new Vector2(0f, -40f), new Vector2(620f, 70f),
                "Hunt as many sheep as you can!", 36, FontStyle.Normal,
                new Color(0.8f, 0.9f, 1f, 1f), TextAnchor.MiddleCenter);

            // === Prompt ===
            CreateText(bg.transform, "Prompt",
                new Vector2(0f, -130f), new Vector2(600f, 60f),
                "[ Pull Trigger to Start ]", 40, FontStyle.Bold,
                new Color(1f, 0.85f, 0.2f, 1f), TextAnchor.MiddleCenter);
        }

        // Called by VRGun when the trigger is pulled and game hasn't started yet
        public void StartGame()
        {
            if (IsGameStarted) return;
            IsGameStarted = true;

            if (menuPanel != null)
                Destroy(menuPanel);

            Debug.Log("[StartMenuManager] Game started — start menu dismissed.");
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private Font GetDynamicFont(int size)
        {
            string[] names = Font.GetOSInstalledFontNames();
            string pick = (names != null && names.Length > 0) ? names[0] : "Arial";
            return Font.CreateDynamicFontFromOSFont(pick, size);
        }

        /// Creates a UI Image panel with explicit anchor and position control.
        private GameObject CreatePanel(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;
            Image img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private void CreateText(Transform parent, string name,
            Vector2 anchoredPos, Vector2 sizeDelta,
            string content, int fontSize, FontStyle style,
            Color color, TextAnchor alignment)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;

            Text txt = obj.AddComponent<Text>();
            txt.font = GetDynamicFont(fontSize);
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.text = content;

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
        }

        // Auto-spawn at scene load
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoSpawn()
        {
            if (FindObjectOfType<StartMenuManager>() == null)
            {
                new GameObject("StartMenuManager").AddComponent<StartMenuManager>();
            }
        }
    }
}
