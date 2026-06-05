#nullable enable
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UI.Smartphone;

namespace BizManPlus.UI.Panel
{
    public static class BizManPlusPanelManager
    {
        private static GameObject? _panel;

        public static void Create(FullMenu fullMenu, Action<string> logger)
        {
            try
            {
                var appsContainer = fullMenu.appsContainer;
                if (appsContainer == null)
                {
                    logger("[BizMan+] Failed to find appsContainer for panel");
                    return;
                }

                _panel = new GameObject("BizManPlusPanel");
                _panel.transform.SetParent(appsContainer.transform, false);

                // Setup RectTransform (stretch to fill)
                var rectTransform = _panel.AddComponent<RectTransform>();
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;

                // Add background image
                var image = _panel.AddComponent<Image>();
                image.color = new Color(0.1f, 0.1f, 0.1f, 1f);

                // Create text child
                var textGO = new GameObject("Text");
                textGO.transform.SetParent(_panel.transform, false);

                var textRect = textGO.AddComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0.5f, 0.5f);
                textRect.anchorMax = new Vector2(0.5f, 0.5f);
                textRect.sizeDelta = new Vector2(400f, 100f);
                textRect.anchoredPosition = Vector2.zero;

                // Add TMP_Text via reflection
                var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro")
                    ?? Type.GetType("TMPro.TextMeshProUGUI");

                if (tmpType != null)
                {
                    var tmpText = textGO.AddComponent(tmpType);

                    var textProp = tmpType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                    textProp?.SetValue(tmpText, "BizMan+");

                    var fontSizeProp = tmpType.GetProperty("fontSize", BindingFlags.Public | BindingFlags.Instance);
                    fontSizeProp?.SetValue(tmpText, 48f);

                    var alignmentProp = tmpType.GetProperty("alignment", BindingFlags.Public | BindingFlags.Instance);
                    if (alignmentProp != null)
                    {
                        var centerValue = Enum.Parse(alignmentProp.PropertyType, "Center");
                        alignmentProp.SetValue(tmpText, centerValue);
                    }

                    var colorProp = tmpType.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
                    colorProp?.SetValue(tmpText, Color.white);
                }

                _panel.SetActive(false);
                logger("[BizMan+] Panel created successfully");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] Error creating panel: {ex.Message}");
            }
        }

        public static void Show(FullMenu fullMenu, Action<string> logger)
        {
            if (_panel == null)
            {
                logger("[BizMan+] Panel not found");
                return;
            }

            var appsContainer = fullMenu.appsContainer;
            if (appsContainer == null)
            {
                logger("[BizMan+] Failed to find appsContainer");
                return;
            }

            // Hide all app panels
            foreach (Transform child in appsContainer.transform)
            {
                child.gameObject.SetActive(false);
            }

            _panel.SetActive(true);
            logger("[BizMan+] Panel displayed");
        }

        public static void Destroy()
        {
            if (_panel != null)
            {
                GameObject.Destroy(_panel);
                _panel = null;
            }
        }
    }
}
