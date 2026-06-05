#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace BizManPlus.UI.Panel
{
    public static class ResourceCategoriesPanel
    {
        private static GameObject? _panel;
        private static readonly Dictionary<string, GameObject> _categoryButtons = new();
        private static Sprite? _roundedBoxSprite;
        private static object? _gameFont;
        
        // Colors matching Rivals App style (RivalLeaderboardButton)
        private static readonly Color ListBg = new Color(0.92f, 0.92f, 0.92f, 1f);               // Normal: light gray (like deselectedBackground)
        private static readonly Color ListBgSelected = Color.white;                              // Selected: white background
        private static readonly Color TextNormal = new Color(0.15f, 0.15f, 0.15f, 1f);           // Normal text: dark gray
        private static readonly Color TextSelected = new Color(0.15f, 0.15f, 0.15f, 1f);        // Selected text: dark gray (same)
        
        private static string? _selectedCategory = null;
        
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
                // Find game assets
                FindGameAssets();

                // Create panel as child of parent
                _panel = new GameObject("ResourceCategories");
                _panel.transform.SetParent(parent, false);

                // Setup RectTransform - left column, ~25% width
                var rectTransform = _panel.AddComponent<RectTransform>();
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = new Vector2(0.25f, 1f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.offsetMin = new Vector2(20f, 20f);
                rectTransform.offsetMax = new Vector2(-10f, -20f);

                // NO background image - let FullMenu blur show through (like BizInsights)

                // Create category buttons
                float startY = -20f;  // Start closer to top
                float buttonHeight = 90f;  // Taller like Rivals entries
                float spacing = 8f;   // Tighter spacing like Rivals list

                for (int i = 0; i < Categories.Length; i++)
                {
                    var category = Categories[i];
                    var yPos = startY - (i * (buttonHeight + spacing));
                    CreateCategoryButton(category, yPos, buttonHeight, logger);
                }
                
                // Select first category by default
                if (Categories.Length > 0)
                {
                    OnCategorySelected(Categories[0]);
                }

                _panel.SetActive(false);
                logger("[BizMan+] Resource categories panel created");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] Error creating categories panel: {ex.Message}");
            }
        }

        private static void FindGameAssets()
        {
            // Find rounded box sprite
            var images = Resources.FindObjectsOfTypeAll<Image>();
            foreach (var img in images)
            {
                if (img.sprite?.name == "white-rounded-box")
                {
                    _roundedBoxSprite = img.sprite;
                    break;
                }
            }

            // Find font via reflection
            var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro")
                ?? Type.GetType("TMPro.TextMeshProUGUI");
            
            if (tmpType != null)
            {
                var texts = Resources.FindObjectsOfTypeAll(tmpType);
                foreach (var text in texts)
                {
                    var fontProp = tmpType.GetProperty("font", BindingFlags.Public | BindingFlags.Instance);
                    var font = fontProp?.GetValue(text);
                    if (font != null)
                    {
                        _gameFont = font;
                        break;
                    }
                }
            }
        }

        private static void CreateCategoryButton(string category, float yPos, float height, Action<string> logger)
        {
            var buttonGO = new GameObject($"Category_{category}");
            buttonGO.transform.SetParent(_panel!.transform, false);

            // RectTransform - match BusinessCellView anchoring
            var rect = buttonGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-32f, height);  // Slight margin on sides
            rect.anchoredPosition = new Vector2(0f, yPos);

            // Background image with rounded box sprite
            var image = buttonGO.AddComponent<Image>();
            if (_roundedBoxSprite != null)
            {
                image.sprite = _roundedBoxSprite;
                image.type = Image.Type.Sliced;
            }
            image.color = ListBg;  // Initial color

            // Button component
            var button = buttonGO.AddComponent<UnityEngine.UI.Button>();
            button.onClick.AddListener(() => OnCategorySelected(category));

            // No hover effect - Rivals style doesn't use hover outline

            // Text container
            var textGO = new GameObject("Text");
            textGO.transform.SetParent(buttonGO.transform, false);

            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(32f, 16f);  // Padding: X=32, Y=16 (more vertical)
            textRect.offsetMax = new Vector2(-32f, -16f);

            // Add TMP_Text via reflection
            var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro")
                ?? Type.GetType("TMPro.TextMeshProUGUI");

            if (tmpType != null)
            {
                var tmpText = textGO.AddComponent(tmpType);

                // Store reference for color changes
                buttonGO.name = $"Category_{category}";  // Ensure name is set for lookup
                
                // Set font
                if (_gameFont != null)
                {
                    var fontProp = tmpType.GetProperty("font", BindingFlags.Public | BindingFlags.Instance);
                    fontProp?.SetValue(tmpText, _gameFont);
                }

                // Set text with localization-style formatting
                var textProp = tmpType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                textProp?.SetValue(tmpText, GetLocalizedCategoryName(category));

                // Set font size - larger like Rivals (32px)
                var fontSizeProp = tmpType.GetProperty("fontSize", BindingFlags.Public | BindingFlags.Instance);
                fontSizeProp?.SetValue(tmpText, 32f);

                // Set initial text color
                var colorProp = tmpType.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
                colorProp?.SetValue(tmpText, TextNormal);

                // Set alignment (left like BusinessCellView)
                var alignmentProp = tmpType.GetProperty("alignment", BindingFlags.Public | BindingFlags.Instance);
                if (alignmentProp != null)
                {
                    var leftValue = Enum.Parse(alignmentProp.PropertyType, "Left");
                    alignmentProp.SetValue(tmpText, leftValue);
                }
            }

            _categoryButtons[category] = buttonGO;
        }
        
        private static string GetLocalizedCategoryName(string category)
        {
            // Return display names for categories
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
        

        private static void OnCategorySelected(string category)
        {
            _selectedCategory = category;
            
            // Update visual selection - match BaTableCellView.VisualizeSelected() pattern
            foreach (var kvp in _categoryButtons)
            {
                bool isSelected = kvp.Key == category;
                var buttonGO = kvp.Value;
                
                // Update background color - Rivals style (white when selected, gray when not)
                var img = buttonGO.GetComponent<Image>();
                if (img != null)
                {
                    img.color = isSelected ? ListBgSelected : ListBg;
                }
                
                // Text stays dark in both states (Rivals style)
                var textTransform = buttonGO.transform.Find("Text");
                if (textTransform != null)
                {
                    var tmpText = textTransform.GetComponent(
                        Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro")
                        ?? Type.GetType("TMPro.TextMeshProUGUI"));
                    
                    if (tmpText != null)
                    {
                        var colorProp = tmpText.GetType().GetProperty("color", 
                            BindingFlags.Public | BindingFlags.Instance);
                        colorProp?.SetValue(tmpText, TextNormal);  // Always dark
                    }
                }
            }
        }

        public static void Show()
        {
            if (_panel != null)
            {
                _panel.SetActive(true);
            }
        }

        public static void Hide()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        public static void Destroy()
        {
            if (_panel != null)
            {
                GameObject.Destroy(_panel);
                _panel = null;
            }
            _categoryButtons.Clear();
        }
    }
}
