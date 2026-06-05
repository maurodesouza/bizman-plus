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
        _context?.Logger.Info("[BizMan+] Button clicked - panel not yet implemented");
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