#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace BizManPlus.UI.Panel
{
    /// <summary>
    /// Resource Categories Panel using CLONED RivalLeaderboardButton
    /// Uses actual game UI elements instead of recreating them manually
    /// </summary>
    public static class ResourceCategoriesPanel
    {
        private static GameObject? _panel;
        private static readonly Dictionary<string, GameObject> _categoryButtons = new();
        private static MonoBehaviour? _templateButton;
        
        private static readonly string[] Categories = {
            "businesses",
            "warehouses", 
            "headquarters",
            "properties",
            "private_residences"
        };

        public static void Create(Transform parent, Action<string> logger)
        {
            try
            {
                // Find template button from Rivals app (must be open first)
                if (!FindTemplateButton())
                {
                    logger("[BizMan+] ERROR: Rivals app not open. Cannot create panel.");
                    logger("[BizMan+] HINT: Open Rivals app first, then click BizMan+");
                    return;
                }

                // Create panel container
                _panel = new GameObject("ResourceCategories");
                _panel.transform.SetParent(parent, false);

                // Setup RectTransform - left column, 18% width (narrower)
                var rectTransform = _panel.AddComponent<RectTransform>();
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = new Vector2(0.18f, 1f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.offsetMin = new Vector2(20f, 20f);
                rectTransform.offsetMax = new Vector2(-10f, -20f);

                // Create category buttons by CLONING
                float startY = -20f;
                float spacing = 24f;  // Gap between items
                
                for (int i = 0; i < Categories.Length; i++)
                {
                    var category = Categories[i];
                    var yPos = startY - (i * (120f + spacing));
                    CreateClonedCategoryButton(category, yPos, logger);
                }
                
                // Select first category by default
                if (Categories.Length > 0)
                {
                    OnCategorySelected(Categories[0], logger);
                }

                _panel.SetActive(false);
                logger("[BizMan+] Resource categories panel created (cloned UI)");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] Error creating panel: {ex.Message}");
            }
        }

        private static bool FindTemplateButton()
        {
            var allMono = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
            _templateButton = allMono.FirstOrDefault(m => m?.GetType().Name == "RivalLeaderboardButton");
            return _templateButton != null;
        }

        private static void CreateClonedCategoryButton(string category, float yPos, Action<string> logger)
        {
            if (_templateButton == null) return;

            // CLONE the template
            var clone = GameObject.Instantiate(_templateButton.gameObject, _panel!.transform);
            clone.name = $"Category_{category}";
            clone.SetActive(true);

            // Position - stretch horizontally within panel
            var rect = clone.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                // 25px margin left/right
                rect.offsetMin = new Vector2(25f, yPos - 120f);
                rect.offsetMax = new Vector2(-25f, yPos);
            }

            // Get the RivalLeaderboardButton component
            var rlbComponent = clone.GetComponents<MonoBehaviour>()
                .FirstOrDefault(m => m?.GetType().Name == "RivalLeaderboardButton");

            if (rlbComponent != null)
            {
                // REMOVE original Rivals click handler
                var buttonField = rlbComponent.GetType().GetField("button",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var button = buttonField?.GetValue(rlbComponent) as UnityEngine.UI.Button;
                
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => OnCategorySelected(category, logger));
                }

                // SET TEXT
                var nameTextField = rlbComponent.GetType().GetField("nameText",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var nameText = nameTextField?.GetValue(rlbComponent);
                
                if (nameText != null)
                {
                    var tmpType = nameText.GetType();
                    var textProp = tmpType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                    textProp?.SetValue(nameText, GetLocalizedCategoryName(category));
                }

                // HIDE rank text
                var rankTextField = rlbComponent.GetType().GetField("rankText",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var rankText = rankTextField?.GetValue(rlbComponent);
                if (rankText != null)
                {
                    var gameObjectProp = rankText.GetType().GetProperty("gameObject");
                    var rankGO = gameObjectProp?.GetValue(rankText) as GameObject;
                    rankGO?.SetActive(false);
                }

                // HIDE stats text
                var statsTextField = rlbComponent.GetType().GetField("statsText",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var statsText = statsTextField?.GetValue(rlbComponent);
                if (statsText != null)
                {
                    var gameObjectProp = statsText.GetType().GetProperty("gameObject");
                    var statsGO = gameObjectProp?.GetValue(statsText) as GameObject;
                    statsGO?.SetActive(false);
                }

                // HIDE icons
                var activeRivalryField = rlbComponent.GetType().GetField("activeRivalryIcon",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var activeRivalry = activeRivalryField?.GetValue(rlbComponent) as Image;
                if (activeRivalry != null)
                    activeRivalry.gameObject.SetActive(false);

                var defeatedField = rlbComponent.GetType().GetField("defeatedIcon",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var defeated = defeatedField?.GetValue(rlbComponent) as Image;
                if (defeated != null)
                    defeated.gameObject.SetActive(false);

                // Set initial visual state (deselected)
                SetVisualState(rlbComponent, false);
            }

            _categoryButtons[category] = clone;
        }

        private static string GetLocalizedCategoryName(string category)
        {
            return category switch
            {
                "businesses" => "Empresas",
                "warehouses" => "Armazéns",
                "headquarters" => "Sedes",
                "properties" => "Imóveis",
                "private_residences" => "Residências",
                _ => category
            };
        }

        private static string? _selectedCategory = null;

        private static void OnCategorySelected(string category, Action<string> logger)
        {
            _selectedCategory = category;
            logger($"[BizMan+] Category selected: {category}");
            
            // Update category button visuals
            foreach (var kvp in _categoryButtons)
            {
                var isSelected = kvp.Key == category;
                var buttonGO = kvp.Value;

                var rlb = buttonGO.GetComponents<MonoBehaviour>()
                    .FirstOrDefault(m => m?.GetType().Name == "RivalLeaderboardButton");

                if (rlb != null)
                {
                    SetVisualState(rlb, isSelected);
                }
            }
            
            // Update content panel data
            ContentPanel.LoadCategoryData(category, logger);
        }

        /// <summary>
        /// Manually sets the visual state (background sprite and text color)
        /// without calling Select/Deselect methods which depend on 'data' field.
        /// </summary>
        private static void SetVisualState(MonoBehaviour rlb, bool isSelected)
        {
            try
            {
                var rlbType = rlb.GetType();
                
                // Set background sprite
                var bgField = rlbType.GetField("backgroundImage",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var bgImage = bgField?.GetValue(rlb) as Image;
                
                if (bgImage != null)
                {
                    var spriteField = isSelected 
                        ? rlbType.GetField("selectedBackground", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                        : rlbType.GetField("deselectedBackground", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    
                    var sprite = spriteField?.GetValue(rlb) as Sprite;
                    if (sprite != null)
                    {
                        bgImage.sprite = sprite;
                        bgImage.type = Image.Type.Sliced;
                    }
                }

                // Set text color
                var nameTextField = rlbType.GetField("nameText",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var nameText = nameTextField?.GetValue(rlb);
                
                if (nameText != null)
                {
                    var colorField = isSelected
                        ? rlbType.GetField("selectedTextColor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                        : rlbType.GetField("deselectedTextColor", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    
                    var color = (Color)(colorField?.GetValue(rlb) ?? Color.white);
                    
                    var colorProp = nameText.GetType().GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
                    colorProp?.SetValue(nameText, color);
                }
            }
            catch { /* Ignore reflection errors */ }
        }

        public static void Show()
        {
            if (_panel != null)
                _panel.SetActive(true);
        }

        public static void Hide()
        {
            if (_panel != null)
                _panel.SetActive(false);
        }

        public static void Destroy()
        {
            if (_panel != null)
            {
                GameObject.Destroy(_panel);
                _panel = null;
            }
            _categoryButtons.Clear();
            _templateButton = null;
            
            ContentPanel.Destroy();
        }
    }
}
