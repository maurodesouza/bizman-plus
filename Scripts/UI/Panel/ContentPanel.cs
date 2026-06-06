#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using BizManPlus.UI.Components;
using BizManPlus.Data;

namespace BizManPlus.UI.Panel
{
    /// <summary>
    /// Right-side content panel showing data tables for selected category.
    /// Creates cell views programmatically for each category type.
    /// </summary>
    public static class ContentPanel
    {
        private static GameObject? _panel;
        private static string? _currentCategory;
        private static bool _simpleTableCreated = false;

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

                // Create SimpleTable (no longer cloning BizMan table)
                SimpleTable.Create(_panel.transform, logger);
                _simpleTableCreated = true;
                
                // Load initial data
                LoadCategoryData("businesses", logger);

                _panel.SetActive(false);
                logger("[BizMan+] ContentPanel created successfully");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] ContentPanel.Create() FAILED: {ex.Message}");
            }
        }

        public static void LoadCategoryData(string category, Action<string> logger)
        {
            _currentCategory = category;
            logger($"[BizMan+] Loading category: {category}");
            
            try
            {
                // Create SimpleTable if needed
                if (!_simpleTableCreated)
                {
                    SimpleTable.Create(_panel!.transform, logger);
                    _simpleTableCreated = true;
                }
                
                // Generate and load data
                var simpleData = CreateSimpleTableData(category, logger);
                SimpleTable.LoadCategory(category, simpleData, logger);
                SimpleTable.Show();
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] ERROR loading data: {ex.Message}");
            }
        }
        
        private static List<SimpleTableRowData> CreateSimpleTableData(string category, Action<string> logger)
        {
            var result = new List<SimpleTableRowData>();
            
            // Para empresas, usar dados reais do jogo
            if (category == "businesses")
            {
                // Coletar dados reais
                BusinessDataCollector.Collect(logger);
                
                logger($"[BizMan+] Loading {BusinessDataCollector.Businesses.Count} businesses");
                
                foreach (var business in BusinessDataCollector.Businesses)
                {
                    var row = new SimpleTableRowData
                    {
                        Id = business.Id,
                        Name = business.DisplayName != "-" ? business.DisplayName : business.BusinessName,
                        Type = business.BusinessType != "-" ? business.BusinessType : business.BusinessName,
                        Status = business.Status != "-" ? business.Status : "Unknown",
                        Value1 = business.OverallSatisfaction > 0 ? $"{business.OverallSatisfaction * 100:N0}%" : "-",
                        Value2 = business.Revenue > 0 ? $"${business.Revenue:N0}" : "-",
                        Value3 = business.Address
                    };
                    result.Add(row);
                }
                
                return result;
            }
            
            // Outras categorias ainda usam dados fake (por enquanto)
            var random = new System.Random();
            for (int i = 1; i <= 10; i++)
            {
                var row = new SimpleTableRowData
                {
                    Id = $"{category}_{i}",
                    Status = "Active"
                };
                
                switch (category)
                {
                    case "warehouses":
                        row.Name = $"Armazém {i}";
                        row.Type = "warehouse";
                        row.Value1 = $"{i * 2} veículos";
                        row.Value2 = $"Recebendo de {i} lugares";
                        row.Value3 = $"Enviando para {i + 1} lugares";
                        break;
                    case "private_residences":
                        row.Name = $"Residência {i}";
                        row.Type = "residence";
                        row.Value1 = $"Endereço {i}";
                        row.Value2 = $"{i * 10}% conforto";
                        row.Value3 = $"{i} moradores";
                        break;
                    case "headquarters":
                        row.Name = $"Sede {i}";
                        row.Type = "headquarters";
                        row.Value1 = $"${random.Next(10000, 50000)}";
                        row.Value2 = $"{random.Next(80, 100)}%";
                        row.Value3 = "Principal";
                        break;
                    case "properties":
                        row.Name = $"Propriedade {i}";
                        row.Type = "property";
                        row.Value1 = $"${random.Next(100000, 1000000)}";
                        row.Value2 = $"{random.Next(1, 5)} estrelas";
                        row.Value3 = "Disponível";
                        break;
                    default:
                        row.Name = $"{category} Item {i}";
                        row.Type = category;
                        row.Value1 = $"Info A {i}";
                        row.Value2 = $"Info B {i}";
                        row.Value3 = $"Info C {i}";
                        break;
                }
                
                result.Add(row);
            }
            
            return result;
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
            // Destroy SimpleTable
            if (_simpleTableCreated)
            {
                SimpleTable.Destroy();
                _simpleTableCreated = false;
            }

            if (_panel != null)
            {
                GameObject.Destroy(_panel);
                _panel = null;
            }
        }
    }
}
