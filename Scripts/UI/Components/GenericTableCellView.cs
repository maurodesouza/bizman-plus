#nullable enable
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace BizManPlus.UI.Components
{
    /// <summary>
    /// Generic table cell view that works with any data type.
    /// Uses reflection to access data properties and update UI.
    /// </summary>
    public class GenericTableCellView : MonoBehaviour
    {
        [Header("Text Components")]
        public Text? nameText;
        public Text? typeText;
        public Text? valueText;
        public Text? extraText;
        
        [Header("Visual")]
        public Image? backgroundImage;
        public Color selectedColor = new Color(0.2f, 0.4f, 0.6f, 1f);
        public Color normalColor = new Color(0.12f, 0.14f, 0.16f, 1f);
        
        private object? _data;
        private bool _isSelected;

        private void Awake()
        {
            // Find text components if not assigned
            if (nameText == null)
                nameText = transform.Find("Name")?.GetComponent<Text>();
            if (typeText == null)
                typeText = transform.Find("Type")?.GetComponent<Text>();
            if (valueText == null)
                valueText = transform.Find("Revenue")?.GetComponent<Text>() 
                    ?? transform.Find("Capacity")?.GetComponent<Text>()
                    ?? transform.Find("Comfort")?.GetComponent<Text>();
            if (extraText == null)
                extraText = transform.Find("Satisfaction")?.GetComponent<Text>()
                    ?? transform.Find("Products")?.GetComponent<Text>();
            if (backgroundImage == null)
                backgroundImage = GetComponent<Image>();
        }

        /// <summary>
        /// Called by BaTable to set data
        /// </summary>
        public virtual void SetData(object data)
        {
            _data = data;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (_data == null) return;
            
            var dataType = _data.GetType();
            
            // Update name
            if (nameText != null)
            {
                var nameValue = GetPropertyValue(_data, "BusinessName") 
                    ?? GetPropertyValue(_data, "Name")
                    ?? "Unknown";
                nameText.text = nameValue?.ToString() ?? "Unknown";
            }
            
            // Update type/subtitle
            if (typeText != null)
            {
                var typeValue = GetPropertyValue(_data, "BusinessType")
                    ?? GetPropertyValue(_data, "Address");
                typeText.text = typeValue?.ToString() ?? "";
            }
            
            // Update value (revenue/capacity/comfort)
            if (valueText != null)
            {
                var revenue = GetPropertyValue(_data, "Revenue");
                if (revenue != null && int.TryParse(revenue.ToString(), out int rev))
                {
                    valueText.text = $"${rev:N0}";
                    valueText.color = new Color(0.2f, 0.8f, 0.2f, 1f);
                }
                else
                {
                    var satisfaction = GetPropertyValue(_data, "Satisfaction");
                    if (satisfaction != null && int.TryParse(satisfaction.ToString(), out int sat))
                    {
                        valueText.text = $"{sat}%";
                        valueText.color = new Color(1f, 0.8f, 0.2f, 1f);
                    }
                }
            }
            
            // Update extra (satisfaction/products)
            if (extraText != null)
            {
                var capacity = GetPropertyValue(_data, "Capacity");
                if (capacity != null)
                {
                    extraText.text = $"Cap: {capacity}";
                    extraText.color = new Color(0.3f, 0.6f, 1f, 1f);
                }
            }
        }

        private object? GetPropertyValue(object target, string propertyName)
        {
            var prop = target.GetType().GetProperty(propertyName,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop != null)
                return prop.GetValue(target);
            
            var field = target.GetType().GetField(propertyName,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            return field?.GetValue(target);
        }

        /// <summary>
        /// Visualize selected state
        /// </summary>
        public virtual void VisualizeSelected(bool selected)
        {
            _isSelected = selected;
            if (backgroundImage != null)
            {
                backgroundImage.color = selected ? selectedColor : normalColor;
            }
            
            // Update text colors
            var texts = GetComponentsInChildren<Text>();
            foreach (var text in texts)
            {
                if (selected)
                {
                    // Make text darker/brighter when selected
                    text.color = new Color(1f, 1f, 1f, 1f);
                }
            }
        }

        /// <summary>
        /// Reset visuals (called by BaTable)
        /// </summary>
        public virtual void ResetVisuals()
        {
            VisualizeSelected(false);
        }
    }
}
