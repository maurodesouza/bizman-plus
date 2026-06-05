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

                // Create main panel container
                _panel = new GameObject("BizManPlusPanel");
                _panel.transform.SetParent(appsContainer.transform, false);

                // Setup RectTransform (stretch to fill)
                var rectTransform = _panel.AddComponent<RectTransform>();
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;

                // NO background - let FullMenu blur show through (transparent like other apps)

                // Create resource categories panel as child (cloned from Rivals)
                ResourceCategoriesPanel.Create(_panel.transform, logger);
                
                // Create content panel for right side (cloned from BizMan table)
                ContentPanel.Create(_panel.transform, logger);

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
            ResourceCategoriesPanel.Show();
            ContentPanel.Show();
            logger("[BizMan+] Panel displayed");
        }

        public static void Hide()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
                ResourceCategoriesPanel.Hide();
                ContentPanel.Hide();
            }
        }

        public static void Destroy()
        {
            ResourceCategoriesPanel.Destroy();
            ContentPanel.Destroy();
            if (_panel != null)
            {
                GameObject.Destroy(_panel);
                _panel = null;
            }
        }

        public static GameObject? GetPanel()
        {
            return _panel;
        }
    }
}
