#nullable enable
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UI.Smartphone;
using UI;
using Extensions;

namespace BizManPlus.UI.Button
{
    public static class FullMenuButton
    {
        private static GameObject? _button;

        public static GameObject? Create(Action<string> logger, Action onClick)
        {
            try
            {
                var fullMenu = InstanceBehavior<UIs>.Instance?.fullMenu;
                if (fullMenu == null)
                {
                    logger("[BizMan+] Failed to find FullMenu");
                    return null;
                }

                // Find and clone the BizMan button
                var buttons = Resources.FindObjectsOfTypeAll<FullMenuAppButton>();
                var templateButton = buttons.FirstOrDefault(b => b != null && b.name == "BizMan");

                if (templateButton == null)
                {
                    logger("[BizMan+] Failed to find BizMan button");
                    return null;
                }

                var parent = templateButton.transform.parent;
                var newButton = GameObject.Instantiate(templateButton.gameObject, parent);
                newButton.name = "BizManPlusButton";
                newButton.SetActive(true);
                newButton.transform.SetAsLastSibling();

                // Customize appearance
                SetButtonText(newButton, "BizMan+");
                SetIconColor(newButton, new Color(0.15f, 0.75f, 0.7f, 1f));

                // Setup click handler
                var buttonComponent = newButton.GetComponent<UnityEngine.UI.Button>();
                if (buttonComponent != null)
                {
                    buttonComponent.onClick.RemoveAllListeners();
                    buttonComponent.onClick.AddListener(() => onClick());
                }

                _button = newButton;
                logger("[BizMan+] BizManPlus button created successfully");
                return _button;
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] Error creating button: {ex.Message}");
                return null;
            }
        }

        private static void SetButtonText(GameObject buttonGO, string newText)
        {
            try
            {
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
            }
            catch { }
        }

        private static void SetIconColor(GameObject buttonGO, Color color)
        {
            try
            {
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

                // Fallback: Find icon by size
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
            catch { }
        }

        public static void Destroy()
        {
            if (_button != null)
            {
                GameObject.Destroy(_button);
                _button = null;
            }
        }
    }
}
