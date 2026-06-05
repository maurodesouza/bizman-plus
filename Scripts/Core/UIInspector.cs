#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace BizManPlus.Core
{
    /// <summary>
    /// Utility to inspect UI components at runtime for replication
    /// </summary>
    public static class UIInspector
    {
        private static readonly StringBuilder _logBuilder = new StringBuilder();

        /// <summary>
        /// Inspects the BizMan table structure (BaTable, EnhancedScroller, etc)
        /// </summary>
        public static void InspectBizManTable(Action<string> logger)
        {
            try
            {
                _logBuilder.Clear();
                _logBuilder.AppendLine("========== UI INSPECTOR: BizMan Table ==========");
                
                // Find BusinessScrollerController in scene
                var allMono = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
                MonoBehaviour? targetController = null;
                
                foreach (var mono in allMono)
                {
                    if (mono == null) continue;
                    if (mono.GetType().Name == "BusinessScrollerController")
                    {
                        targetController = mono;
                        break;
                    }
                }

                if (targetController == null)
                {
                    logger("[UIInspector] No BusinessScrollerController found. Open BizMan app first!");
                    return;
                }

                var go = targetController.gameObject;
                _logBuilder.AppendLine($"Found: {go.name}");
                _logBuilder.AppendLine($"Path: {GetGameObjectPath(go)}");
                _logBuilder.AppendLine($"Active: {go.activeInHierarchy}");
                _logBuilder.AppendLine();

                // Inspect the BaTable base class fields
                InspectBaTableFields(targetController);
                
                // Inspect EnhancedScroller
                InspectEnhancedScroller(targetController);
                
                // Inspect prefab
                InspectCellPrefab(targetController);
                
                // Inspect RectTransform
                InspectRectTransform(go.transform, "Table Root");

                logger(_logBuilder.ToString());
            }
            catch (Exception ex)
            {
                logger($"[UIInspector] Error: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private static void InspectBaTableFields(MonoBehaviour baTable)
        {
            _logBuilder.AppendLine("--- BaTable Fields ---");
            
            var type = baTable.GetType();
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            
            foreach (var field in fields)
            {
                var value = field.GetValue(baTable);
                var valueStr = value == null ? "NULL" : value.GetType().Name;
                
                // Highlight key fields
                if (field.Name == "prefab" || field.Name == "scroller" || field.Name == "data")
                {
                    _logBuilder.AppendLine($"  [{field.Name}]: {valueStr} <--- KEY FIELD");
                }
                else if (field.Name.Contains("order") || field.Name.Contains("filter"))
                {
                    _logBuilder.AppendLine($"  [{field.Name}]: {valueStr}");
                }
            }
            
            _logBuilder.AppendLine();
        }

        private static void InspectEnhancedScroller(MonoBehaviour baTable)
        {
            _logBuilder.AppendLine("--- EnhancedScroller ---");
            
            var type = baTable.GetType();
            var scrollerField = type.GetField("scroller", 
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            
            var scroller = scrollerField?.GetValue(baTable);
            if (scroller == null)
            {
                _logBuilder.AppendLine("  scroller field is NULL");
                return;
            }
            
            var scrollerType = scroller.GetType();
            _logBuilder.AppendLine($"  Type: {scrollerType.Name}");
            
            // Inspect scroll direction
            var scrollDirectionProp = scrollerType.GetProperty("ScrollDirection");
            if (scrollDirectionProp != null)
            {
                var direction = scrollDirectionProp.GetValue(scroller);
                _logBuilder.AppendLine($"  ScrollDirection: {direction}");
            }
            
            // Inspect cell view size
            var cellViewSizeField = scrollerType.GetField("cellViewSize",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (cellViewSizeField != null)
            {
                var size = cellViewSizeField.GetValue(scroller);
                _logBuilder.AppendLine($"  cellViewSize: {size}");
            }
            
            // Inspect spacing
            var spacingField = scrollerType.GetField("spacing",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (spacingField != null)
            {
                var spacing = spacingField.GetValue(scroller);
                _logBuilder.AppendLine($"  spacing: {spacing}");
            }
            
            _logBuilder.AppendLine();
        }

        private static void InspectCellPrefab(MonoBehaviour baTable)
        {
            _logBuilder.AppendLine("--- Cell Prefab (BusinessCellView) ---");
            
            var type = baTable.GetType();
            var prefabField = type.GetField("prefab",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            
            var prefab = prefabField?.GetValue(baTable);
            if (prefab == null)
            {
                _logBuilder.AppendLine("  prefab field is NULL");
                return;
            }
            
            var prefabType = prefab.GetType();
            var prefabGO = (prefab as MonoBehaviour)?.gameObject;
            
            _logBuilder.AppendLine($"  Type: {prefabType.Name}");
            _logBuilder.AppendLine($"  Name: {prefabGO?.name}");
            
            // Inspect fields on the cell view
            var cellFields = prefabType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var field in cellFields)
            {
                if (field.GetCustomAttributes(typeof(SerializeField), false).Length > 0 || field.IsPublic)
                {
                    _logBuilder.AppendLine($"    [Serialized] {field.Name}: {field.FieldType.Name}");
                }
            }
            
            _logBuilder.AppendLine();
        }

        private static void InspectRectTransform(Transform t, string label)
        {
            _logBuilder.AppendLine($"--- RectTransform: {label} ---");
            
            var rect = t.GetComponent<RectTransform>();
            if (rect == null)
            {
                _logBuilder.AppendLine("  No RectTransform found");
                return;
            }
            
            _logBuilder.AppendLine($"  anchorMin: {rect.anchorMin}");
            _logBuilder.AppendLine($"  anchorMax: {rect.anchorMax}");
            _logBuilder.AppendLine($"  pivot: {rect.pivot}");
            _logBuilder.AppendLine($"  sizeDelta: {rect.sizeDelta}");
            _logBuilder.AppendLine($"  anchoredPosition: {rect.anchoredPosition}");
            _logBuilder.AppendLine($"  offsetMin: {rect.offsetMin}");
            _logBuilder.AppendLine($"  offsetMax: {rect.offsetMax}");
            _logBuilder.AppendLine();
        }

        private static string GetGameObjectPath(GameObject go)
        {
            var path = go.name;
            var current = go.transform.parent;
            while (current != null)
            {
                path = $"{current.name}/{path}";
                current = current.parent;
            }
            return path;
        }
    }
}
