#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using BizManPlus.UI.Components;

namespace BizManPlus.UI.Panel
{
    /// <summary>
    /// Right-side content panel showing data tables for selected category.
    /// Creates cell views programmatically for each category type.
    /// </summary>
    public static class ContentPanel
    {
        private static GameObject? _panel;
        private static MonoBehaviour? _clonedTableController;
        private static string? _currentCategory;
        private static Type? _cellViewType;
        private static Type? _dataModelType;
        
        // Store prefabs for each category
        private static readonly Dictionary<string, GameObject> _categoryPrefabs = new();

        public static void Create(Transform parent, Action<string> logger)
        {
            try
            {
                logger("[BizMan+] ContentPanel.Create() START");
                
                // Create panel container (right side, 82% width)
                _panel = new GameObject("ContentPanel");
                _panel.transform.SetParent(parent, false);

                // Setup RectTransform - right side
                var rectTransform = _panel.AddComponent<RectTransform>();
                rectTransform.anchorMin = new Vector2(0.18f, 0f);
                rectTransform.anchorMax = Vector2.one;
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.offsetMin = new Vector2(10f, 20f);
                rectTransform.offsetMax = new Vector2(-20f, -20f);

                // Attempt to clone table structure from BizMan
                if (!CloneBizManTable(logger))
                {
                    logger("[BizMan+] WARN: Could not clone table. BizMan not open?");
                    CreatePlaceholder(logger);
                }
                else
                {
                    // Create prefabs for each category
                    CreateCategoryPrefabs(logger);
                    
                    // Load initial data
                    LoadCategoryData("businesses", logger);
                }

                _panel.SetActive(false);
                logger("[BizMan+] ContentPanel created successfully");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] ContentPanel.Create() FAILED: {ex.Message}");
            }
        }

        private static void CreatePlaceholder(Action<string> logger)
        {
            var textGO = new GameObject("PlaceholderText");
            textGO.transform.SetParent(_panel!.transform, false);
            
            var rect = textGO.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            
            var text = textGO.AddComponent<Text>();
            text.text = "Open BizMan app first\nto load table structure";
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
        }

        private static bool CloneBizManTable(Action<string> logger)
        {
            logger("[BizMan+] Attempting to clone BizMan table...");
            
            var allMono = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
            var original = allMono.FirstOrDefault(m => m?.GetType().Name == "BusinessScrollerController");
            
            if (original == null)
            {
                logger("[BizMan+] BusinessScrollerController not found");
                return false;
            }
            
            var clone = GameObject.Instantiate(original.gameObject, _panel!.transform);
            clone.name = "ClonedTable";
            clone.SetActive(true);
            
            _clonedTableController = clone.GetComponents<MonoBehaviour>()
                .FirstOrDefault(m => m?.GetType().Name == "BusinessScrollerController");
            
            if (_clonedTableController == null)
            {
                logger("[BizMan+] ERROR: Controller not found on clone");
                return false;
            }
            
            // Reposition to fill parent
            var rect = clone.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            
            // Get types from original for later use
            var originalType = _clonedTableController.GetType();
            var baseType = originalType.BaseType;
            
            // Get prefab type
            var prefabField = baseType?.GetField("prefab",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var originalPrefab = prefabField?.GetValue(_clonedTableController);
            if (originalPrefab != null)
            {
                _cellViewType = originalPrefab.GetType();
                logger($"[BizMan+] CellView type: {_cellViewType.Name}");
            }
            
            // Get data model type from generic arguments
            var genericArgs = baseType?.GetGenericArguments();
            if (genericArgs != null && genericArgs.Length >= 2)
            {
                _dataModelType = genericArgs[1]; // TModel is second argument
                logger($"[BizMan+] Data model type: {_dataModelType.Name}");
            }
            
            // Clear original listeners
            ClearOriginalListeners(_clonedTableController, logger);
            
            logger("[BizMan+] Table cloned successfully");
            return true;
        }

        private static void ClearOriginalListeners(MonoBehaviour controller, Action<string> logger)
        {
            try
            {
                var type = controller.GetType();
                var onRowSelectedField = type.GetField("onRowSelected",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                
                if (onRowSelectedField != null)
                {
                    var unityEvent = onRowSelectedField.GetValue(controller);
                    if (unityEvent != null)
                    {
                        var removeAllMethod = unityEvent.GetType().GetMethod("RemoveAllListeners");
                        removeAllMethod?.Invoke(unityEvent, null);
                    }
                }
            }
            catch { /* Ignore */ }
        }

        private static void CreateCategoryPrefabs(Action<string> logger)
        {
            logger("[BizMan+] Creating category prefabs...");
            
            // Clone the original BusinessCellView prefab from the table
            // This ensures compatibility with BaTable/EnhancedScroller
            var originalPrefab = GetOriginalCellPrefab(logger);
            
            if (originalPrefab != null)
            {
                // Use the same prefab for all categories (visual adaptation happens in the cell)
                _categoryPrefabs["businesses"] = ClonePrefab(originalPrefab, "BusinessCell", logger);
                _categoryPrefabs["warehouses"] = ClonePrefab(originalPrefab, "WarehouseCell", logger);
                _categoryPrefabs["private_residences"] = ClonePrefab(originalPrefab, "ResidenceCell", logger);
                _categoryPrefabs["headquarters"] = ClonePrefab(originalPrefab, "BusinessCell", logger);
                _categoryPrefabs["properties"] = ClonePrefab(originalPrefab, "BusinessCell", logger);
            }
            else
            {
                logger("[BizMan+] WARN: Could not get original prefab, using fallback");
                // Fallback - all use same
                var fallback = new GameObject("FallbackCell");
                fallback.SetActive(false);
                fallback.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 100);
                fallback.AddComponent<Image>().color = new Color(0.12f, 0.14f, 0.16f, 1f);
                
                foreach (var cat in new[] { "businesses", "warehouses", "private_residences", "headquarters", "properties" })
                    _categoryPrefabs[cat] = fallback;
            }
            
            logger($"[BizMan+] Created {_categoryPrefabs.Count} prefabs");
        }
        
        private static string GetGameObjectPath(GameObject go)
        {
            var path = go.name;
            var parent = go.transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            return path;
        }

        private static GameObject? GetOriginalCellPrefab(Action<string> logger)
        {
            try
            {
                logger("[BizMan+] Searching for BusinessScrollerController...");
                var allMono = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
                logger($"[BizMan+] Found {allMono.Length} MonoBehaviours");
                
                // Find ALL controllers of this type
                var allControllers = allMono.Where(m => m?.GetType().Name == "BusinessScrollerController").ToList();
                logger($"[BizMan+] Found {allControllers.Count} BusinessScrollerControllers:");
                foreach (var c in allControllers)
                {
                    var path = GetGameObjectPath(c!.gameObject);
                    logger($"[BizMan+]   - {c.name} (path: {path})");
                }
                
                // Find the ORIGINAL controller (not our clone)
                // The original is under Canvases/FullMenu/Canvas/AppsContainer/BizMan
                var original = allControllers.FirstOrDefault(m => 
                    m?.gameObject?.name != "ClonedTable" && 
                    !GetGameObjectPath(m!.gameObject).Contains("ContentPanel"));
                
                if (original == null)
                {
                    logger("[BizMan+] ERROR: BusinessScrollerController not found!");
                    return null;
                }
                
                logger($"[BizMan+] Found controller: {original.name}");
                
                var type = original.GetType();
                var baseType = type.BaseType;
                logger($"[BizMan+] Controller type: {type.Name}, Base: {baseType?.Name}");
                
                var prefabField = baseType?.GetField("prefab",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                
                if (prefabField == null)
                {
                    logger("[BizMan+] ERROR: prefab field not found in base type!");
                    // Try on controller type itself
                    prefabField = type.GetField("prefab",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (prefabField == null)
                    {
                        logger("[BizMan+] ERROR: prefab field not found in controller type either!");
                        return null;
                    }
                }
                
                var prefab = prefabField.GetValue(original);
                if (prefab == null)
                {
                    logger("[BizMan+] ERROR: prefab field value is null!");
                    return null;
                }
                
                logger($"[BizMan+] Prefab found: {prefab.GetType().Name}");
                
                // prefab is a MonoBehaviour component, get its GameObject
                if (prefab is MonoBehaviour mb)
                {
                    logger($"[BizMan+] Returning prefab GameObject: {mb.gameObject.name}");
                    return mb.gameObject;
                }
                
                logger("[BizMan+] ERROR: Prefab is not a MonoBehaviour!");
                return null;
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] ERROR getting original prefab: {ex.Message}\n{ex.StackTrace}");
                return null;
            }
        }
        
        private static GameObject ClonePrefab(GameObject original, string name, Action<string> logger)
        {
            var clone = GameObject.Instantiate(original);
            clone.name = name;
            clone.SetActive(false);
            return clone;
        }

        public static void LoadCategoryData(string category, Action<string> logger)
        {
            if (_clonedTableController == null)
            {
                logger("[BizMan+] No table to load data into");
                return;
            }
            
            _currentCategory = category;
            logger($"[BizMan+] Loading category: {category}");
            
            try
            {
                var controllerType = _clonedTableController.GetType();
                var baseType = controllerType.BaseType;
                
                // 1. Set the prefab for this category
                if (_categoryPrefabs.TryGetValue(category, out var prefab))
                {
                    var prefabField = baseType?.GetField("prefab",
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    
                    if (prefabField != null)
                    {
                        prefabField.SetValue(_clonedTableController, prefab.GetComponent(_cellViewType!));
                        logger($"[BizMan+] Set prefab to {prefab.name}");
                    }
                }
                
                // 2. Clear existing data
                var dataField = baseType?.GetField("data",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                
                if (dataField == null)
                {
                    logger("[BizMan+] ERROR: data field not found");
                    return;
                }
                
                var dataList = dataField.GetValue(_clonedTableController);
                if (dataList == null)
                {
                    logger("[BizMan+] ERROR: data list is null");
                    return;
                }
                
                var clearMethod = dataList.GetType().GetMethod("Clear");
                clearMethod?.Invoke(dataList, null);
                
                // 3. Generate fake data
                var fakeData = CreateFakeData(category, logger);
                var addMethod = dataList.GetType().GetMethod("Add");
                
                foreach (var item in fakeData)
                {
                    addMethod?.Invoke(dataList, new object[] { item });
                }
                
                logger($"[BizMan+] Added {fakeData.Count} items");
                
                // 4. Reload scroller
                ReloadScroller(logger);
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] ERROR loading data: {ex.Message}");
            }
        }

        private static List<object> CreateFakeData(string category, Action<string> logger)
        {
            var result = new List<object>();
            
            if (_dataModelType == null) return result;
            
            string[] names = category switch
            {
                "businesses" => new[] { "Café Central", "Loja Fashion", "Tech Store", "Restaurante Bom", "Padaria Doce" },
                "warehouses" => new[] { "Armazém Principal", "Depósito Norte", "Galpão Sul", "Storage Central", "Warehouse 5" },
                "private_residences" => new[] { "Casa Principal", "Apartamento Luxo", "Residência Família" },
                "headquarters" => new[] { "Sede Corporativa", "HQ Principal", "Matriz" },
                "properties" => new[] { "Imóvel Comercial", "Loja Alugada", "Escritório", "Sala Comercial", "Galpão" },
                _ => new[] { "Item 1", "Item 2", "Item 3" }
            };
            
            int count = category switch
            {
                "businesses" => 10,
                "warehouses" => 5,
                "private_residences" => 3,
                "headquarters" => 3,
                "properties" => 5,
                _ => 3
            };
            
            for (int i = 0; i < count; i++)
            {
                try
                {
                    var fakeModel = CreateFakeModel(names[i % names.Length] + $" {i + 1}", category, i, logger);
                    if (fakeModel != null)
                    {
                        result.Add(fakeModel);
                    }
                }
                catch (Exception ex)
                {
                    logger($"[BizMan+] WARN creating fake item {i}: {ex.Message}");
                }
            }
            
            return result;
        }

        private static object? CreateFakeModel(string name, string category, int index, Action<string> logger)
        {
            if (_dataModelType == null) return null;
            
            try
            {
                // Use FormatterServices to create uninitialized object
                var instance = System.Runtime.Serialization.FormatterServices
                    .GetUninitializedObject(_dataModelType);
                
                // Set common properties (with individual try/catch)
                SafeSetProperty(instance, "Id", $"fake_{category}_{index}", logger);
                
                // Set category-specific properties
                switch (category)
                {
                    case "businesses":
                    case "headquarters":
                    case "properties":
                        SafeSetProperty(instance, "BusinessName", name, logger);
                        SafeSetProperty(instance, "BusinessType", category, logger);
                        SafeSetProperty(instance, "Satisfaction", UnityEngine.Random.Range(50, 100), logger);
                        SafeSetProperty(instance, "Revenue", UnityEngine.Random.Range(1000, 50000), logger);
                        break;
                        
                    case "warehouses":
                        SafeSetProperty(instance, "BusinessName", name, logger);
                        SafeSetProperty(instance, "BusinessType", "Warehouse", logger);
                        SafeSetProperty(instance, "Satisfaction", UnityEngine.Random.Range(80, 100), logger);
                        SafeSetProperty(instance, "Revenue", UnityEngine.Random.Range(500, 2000), logger);
                        break;
                        
                    case "private_residences":
                        SafeSetProperty(instance, "BusinessName", name, logger);
                        SafeSetProperty(instance, "BusinessType", "Residence", logger);
                        SafeSetProperty(instance, "Satisfaction", UnityEngine.Random.Range(70, 100), logger);
                        SafeSetProperty(instance, "Revenue", 0, logger);
                        break;
                }
                
                return instance;
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] CreateFakeModel failed: {ex.Message}");
                return null;
            }
        }

        private static void SafeSetProperty(object? target, string propertyName, object value, Action<string> logger)
        {
            try
            {
                SetProperty(target, propertyName, value);
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] WARN: Could not set {propertyName}: {ex.Message}");
            }
        }

        private static void SetProperty(object? target, string propertyName, object value)
        {
            if (target == null) return;
            
            var prop = target.GetType().GetProperty(propertyName, 
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(target, value);
                return;
            }
            
            var field = target.GetType().GetField(propertyName, 
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            field?.SetValue(target, value);
        }

        private static void ReloadScroller(Action<string> logger)
        {
            try
            {
                var controllerType = _clonedTableController!.GetType();
                
                var scrollerField = controllerType.GetField("scroller",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var scroller = scrollerField?.GetValue(_clonedTableController);
                
                if (scroller == null)
                {
                    logger("[BizMan+] WARN: scroller not found");
                    return;
                }
                
                var reloadMethod = scroller.GetType().GetMethod("ReloadData");
                reloadMethod?.Invoke(scroller, null);
                
                logger("[BizMan+] Scroller reloaded");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] WARN reloading scroller: {ex.Message}");
            }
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
            _clonedTableController = null;
            _categoryPrefabs.Clear();
        }
    }
}
