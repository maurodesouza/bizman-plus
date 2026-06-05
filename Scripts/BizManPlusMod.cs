#nullable enable
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BAModAPI;
using Extensions;
using UI;
using UI.Smartphone;
using UnityEngine;
using UnityEngine.UI;

[assembly: RegisterModClass(typeof(BizManPlusMod))]
[assembly: RegisterModClass(typeof(BizManPlusCityMod))]

[ModEntryOnInitializationLoad]
public class BizManPlusMod : IModBigAmbitions
{
    private ModContext? _context;
    private static GameObject? _bizHubButton;
    private static GameObject? _bizManPlusPanel;

    public string[] RelativeAssetBundlePaths => Array.Empty<string>();

    public Task OnLoadAsync(ModContext context)
    {
        _context = context;
        ModEvents.onModsLoaded += OnModsLoaded;
        return Task.CompletedTask;
    }

    public Task OnUnloadAsync()
    {
        ModEvents.onModsLoaded -= OnModsLoaded;
        if (_bizHubButton != null)
        {
            GameObject.Destroy(_bizHubButton);
            _bizHubButton = null;
        }
        if (_bizManPlusPanel != null)
        {
            GameObject.Destroy(_bizManPlusPanel);
            _bizManPlusPanel = null;
        }
        return Task.CompletedTask;
    }

    private void OnModsLoaded()
    {
        CloneButton();
    }

    private void CloneButton()
    {
        try
        {
            var fullMenu = InstanceBehavior<UIs>.Instance?.fullMenu;
            if (fullMenu == null)
            {
                _context?.Logger.Error("[BizMan+] Failed to find FullMenu");
                return;
            }

            // Find and clone the BizMan button
            var buttons = Resources.FindObjectsOfTypeAll<FullMenuAppButton>();
            var templateButton = buttons.FirstOrDefault(b => b != null && b.name == "BizMan");

            if (templateButton == null)
            {
                _context?.Logger.Error("[BizMan+] Failed to find BizMan button");
                return;
            }

            var parent = templateButton.transform.parent;
            var newButton = GameObject.Instantiate(templateButton.gameObject, parent);
            newButton.name = "BizManPlusButton";
            newButton.SetActive(true);
            newButton.transform.SetAsLastSibling();

            // Customize the button appearance
            SetButtonTextViaReflection(newButton, "BizMan+");
            SetIconColorViaReflection(newButton, new Color(0.15f, 0.75f, 0.7f, 1f));

            // Setup click handler
            var buttonComponent = newButton.GetComponent<Button>();
            if (buttonComponent != null)
            {
                buttonComponent.onClick.RemoveAllListeners();
                buttonComponent.onClick.AddListener(OnBizHubButtonClicked);
            }

            _bizHubButton = newButton;
            _context?.Logger.Info("[BizMan+] BizManPlus button created successfully");

            // Create the panel
            CreateBizManPlusPanel(fullMenu);
        }
        catch (Exception ex)
        {
            _context?.Logger.Error($"[BizMan+] Error creating button: {ex.Message}");
        }
    }

    private void SetButtonTextViaReflection(GameObject buttonGO, string newText)
    {
        try
        {
            // Try TextLocalizationComponent.SetValue via reflection (BizInsights approach)
            var appButton = buttonGO.GetComponent<AppButton>();
            if (appButton != null)
            {
                var appTitleField = typeof(AppButton).GetField("appTitle", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                
                if (appTitleField != null)
                {
                    var appTitle = appTitleField.GetValue(appButton);
                    if (appTitle != null)
                    {
                        var setValueMethod = appTitle.GetType().GetMethod("SetValue", 
                            BindingFlags.Public | BindingFlags.Instance,
                            null,
                            new Type[] { typeof(string), typeof(bool) },
                            null);
                        
                        if (setValueMethod != null)
                        {
                            setValueMethod.Invoke(appTitle, new object[] { newText, true });
                            return;
                        }
                    }
                }
            }
            
            // Fallback: Set TMP_Text directly via reflection
            var components = buttonGO.GetComponentsInChildren<Component>(true);
            foreach (var c in components)
            {
                var type = c.GetType();
                var typeName = type.FullName ?? type.Name;
                
                if (typeName == "TMPro.TextMeshProUGUI")
                {
                    var textProperty = type.GetProperty("text", 
                        BindingFlags.Public | BindingFlags.Instance);
                    
                    if (textProperty != null)
                    {
                        textProperty.SetValue(c, newText);
                        return;
                    }
                }
            }
            
            _context?.Logger.Error("[BizMan+] Failed to set button text");
        }
        catch (Exception ex)
        {
            _context?.Logger.Error($"[BizMan+] Error setting button text: {ex.Message}");
        }
    }

    private void SetIconColorViaReflection(GameObject buttonGO, Color color)
    {
        try
        {
            // Try to access private 'icon' field via reflection
            var appButton = buttonGO.GetComponent<AppButton>();
            if (appButton != null)
            {
                var iconField = typeof(AppButton).GetField("icon", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                
                if (iconField != null)
                {
                    var iconImage = iconField.GetValue(appButton) as Image;
                    if (iconImage != null)
                    {
                        iconImage.color = color;
                        return;
                    }
                }
            }
            
            // Fallback: Find icon by size (BizInsights strategy)
            var images = buttonGO.GetComponentsInChildren<Image>(true);
            foreach (var img in images)
            {
                if (img == null) continue;
                
                var rect = img.GetComponent<RectTransform>();
                if (rect != null && rect.rect.width > 40f)
                {
                    img.color = color;
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            _context?.Logger.Error($"[BizMan+] Error setting icon color: {ex.Message}");
        }
    }

    private void OnBizHubButtonClicked()
    {
        try
        {
            var fullMenu = InstanceBehavior<UIs>.Instance?.fullMenu;
            if (fullMenu == null)
            {
                _context?.Logger.Error("[BizMan+] Failed to find FullMenu");
                return;
            }

            // Get appsContainer via reflection (it's public but we access it safely)
            var appsContainer = fullMenu.appsContainer;
            if (appsContainer == null)
            {
                _context?.Logger.Error("[BizMan+] Failed to find appsContainer");
                return;
            }

            // Hide all app panels
            foreach (Transform child in appsContainer.transform)
            {
                child.gameObject.SetActive(false);
            }

            // Show BizManPlus panel
            if (_bizManPlusPanel != null)
            {
                _bizManPlusPanel.SetActive(true);
                _context?.Logger.Info("[BizMan+] Panel displayed");
            }
            else
            {
                _context?.Logger.Error("[BizMan+] Panel not found");
            }
        }
        catch (Exception ex)
        {
            _context?.Logger.Error($"[BizMan+] Error showing panel: {ex.Message}");
        }
    }

    private void CreateBizManPlusPanel(FullMenu fullMenu)
    {
        try
        {
            var appsContainer = fullMenu.appsContainer;
            if (appsContainer == null)
            {
                _context?.Logger.Error("[BizMan+] Failed to find appsContainer for panel");
                return;
            }

            // Create panel GameObject
            _bizManPlusPanel = new GameObject("BizManPlusPanel");
            _bizManPlusPanel.transform.SetParent(appsContainer.transform, false);

            // Setup RectTransform (stretch to fill)
            var rectTransform = _bizManPlusPanel.AddComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            // Add background image
            var image = _bizManPlusPanel.AddComponent<Image>();
            image.color = new Color(0.1f, 0.1f, 0.1f, 1f);

            // Create text child
            var textGO = new GameObject("Text");
            textGO.transform.SetParent(_bizManPlusPanel.transform, false);

            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(400f, 100f);
            textRect.anchoredPosition = Vector2.zero;

            // Add TMP_Text via reflection (to avoid direct TMPro dependency)
            var tmpType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
            if (tmpType == null)
            {
                tmpType = Type.GetType("TMPro.TextMeshProUGUI");
            }

            if (tmpType != null)
            {
                var tmpText = textGO.AddComponent(tmpType);

                // Set text via reflection
                var textProp = tmpType.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                if (textProp != null)
                {
                    textProp.SetValue(tmpText, "BizMan+");
                }

                // Set font size
                var fontSizeProp = tmpType.GetProperty("fontSize", BindingFlags.Public | BindingFlags.Instance);
                if (fontSizeProp != null)
                {
                    fontSizeProp.SetValue(tmpText, 48f);
                }

                // Set alignment to center
                var alignmentProp = tmpType.GetProperty("alignment", BindingFlags.Public | BindingFlags.Instance);
                if (alignmentProp != null)
                {
                    var alignmentType = alignmentProp.PropertyType;
                    var centerValue = Enum.Parse(alignmentType, "Center");
                    alignmentProp.SetValue(tmpText, centerValue);
                }

                // Set color
                var colorProp = tmpType.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
                if (colorProp != null)
                {
                    colorProp.SetValue(tmpText, Color.white);
                }
            }

            // Start hidden
            _bizManPlusPanel.SetActive(false);

            _context?.Logger.Info("[BizMan+] Panel created successfully");
        }
        catch (Exception ex)
        {
            _context?.Logger.Error($"[BizMan+] Error creating panel: {ex.Message}");
        }
    }
}

[ModEntryOnCityLoad]
public class BizManPlusCityMod : IModBigAmbitions
{
    public string[] RelativeAssetBundlePaths => Array.Empty<string>();

    public Task OnLoadAsync(ModContext context)
    {
        return Task.CompletedTask;
    }

    public Task OnUnloadAsync()
    {
        return Task.CompletedTask;
    }
}