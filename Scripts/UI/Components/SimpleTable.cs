#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BizManPlus.UI.Components
{
    /// <summary>
    /// Simple custom table using ScrollRect + VerticalLayoutGroup.
    /// Supports different cell layouts per category.
    /// </summary>
    public static class SimpleTable
    {
        private static GameObject? _tableContainer;
        private static GameObject? _contentContainer;
        private static readonly List<GameObject> _cells = new();
        private static string? _currentCategory;

        /// <summary>
        /// Creates a simple table with scroll
        /// </summary>
        public static void Create(Transform parent, Action<string> logger)
        {
            try
            {
                logger("[BizMan+] SimpleTable.Create() START");

                // Create main container
                _tableContainer = new GameObject("SimpleTable");
                _tableContainer.transform.SetParent(parent, false);

                // Setup RectTransform - fill parent
                var rectTransform = _tableContainer.AddComponent<RectTransform>();
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;

                // Add ScrollRect
                var scrollRect = _tableContainer.AddComponent<ScrollRect>();
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
                scrollRect.movementType = ScrollRect.MovementType.Clamped;

                // Create viewport
                var viewport = new GameObject("Viewport");
                viewport.transform.SetParent(_tableContainer.transform, false);
                var viewportRect = viewport.AddComponent<RectTransform>();
                viewportRect.anchorMin = Vector2.zero;
                viewportRect.anchorMax = Vector2.one;
                viewportRect.offsetMin = Vector2.zero;
                viewportRect.offsetMax = Vector2.zero;

                // No background - transparent viewport

                // Create content container
                _contentContainer = new GameObject("Content");
                _contentContainer.transform.SetParent(viewport.transform, false);
                var contentRect = _contentContainer.AddComponent<RectTransform>();
                contentRect.anchorMin = new Vector2(0, 1);
                contentRect.anchorMax = Vector2.one;
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.offsetMin = new Vector2(0, 0);
                contentRect.offsetMax = new Vector2(0, 0);

                // Add VerticalLayoutGroup
                var layoutGroup = _contentContainer.AddComponent<VerticalLayoutGroup>();
                layoutGroup.padding = new RectOffset(40, 40, 40, 40);  // DOBRADO
                layoutGroup.spacing = 20f;  // DOBRADO: 10->20
                layoutGroup.childAlignment = TextAnchor.UpperLeft;
                layoutGroup.childControlWidth = true;
                layoutGroup.childControlHeight = false;
                layoutGroup.childForceExpandWidth = true;
                layoutGroup.childForceExpandHeight = false;

                // Add ContentSizeFitter
                var sizeFitter = _contentContainer.AddComponent<ContentSizeFitter>();
                sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // Setup ScrollRect references
                scrollRect.viewport = viewportRect;
                scrollRect.content = contentRect;

                logger("[BizMan+] SimpleTable created successfully");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] SimpleTable.Create() FAILED: {ex.Message}");
            }
        }

        /// <summary>
        /// Load data for a specific category
        /// </summary>
        public static void LoadCategory(string category, List<SimpleTableRowData> data, Action<string> logger)
        {
            try
            {
                logger($"[BizMan+] SimpleTable.LoadCategory: {category} ({data.Count} items)");
                _currentCategory = category;

                // Clear existing cells
                ClearCells();

                // Create header row
                CreateHeaderRow(category, logger);

                // Create data rows
                foreach (var row in data)
                {
                    CreateDataRow(row, category, logger);
                }

                logger($"[BizMan+] SimpleTable loaded {data.Count} rows");
            }
            catch (Exception ex)
            {
                logger($"[BizMan+] SimpleTable.LoadCategory FAILED: {ex.Message}");
            }
        }

        private static void CreateHeaderRow(string category, Action<string> logger)
        {
            var header = new GameObject("Header");
            header.transform.SetParent(_contentContainer!.transform, false);

            var rect = header.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0, 100);  // DOBRADO: 50->100

            var image = header.AddComponent<Image>();
            image.color = Color.white;  // BRANCO

            // Add header texts based on category
            var headers = GetHeadersForCategory(category);
            CreateRowTexts(header, headers, true, logger);
        }

        private static void CreateDataRow(SimpleTableRowData data, string category, Action<string> logger)
        {
            var row = new GameObject($"Row_{data.Id}");
            row.transform.SetParent(_contentContainer!.transform, false);

            var rect = row.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0, 160);  // DOBRADO: 80->160

            var image = row.AddComponent<Image>();
            // Cinza/azul pastel mais escuro (escurecido 30%)
            image.color = new Color(0.525f, 0.56f, 0.595f, 1f);

            // Add row texts based on category
            var values = GetValuesForRow(data, category);
            CreateRowTexts(row, values, false, logger);

            _cells.Add(row);
        }

        private static void CreateRowTexts(GameObject row, string[] texts, bool isHeader, Action<string> logger)
        {
            float width = 1f / texts.Length;

            for (int i = 0; i < texts.Length; i++)
            {
                var textGO = new GameObject($"Text_{i}");
                textGO.transform.SetParent(row.transform, false);

                var rect = textGO.AddComponent<RectTransform>();
                rect.anchorMin = new Vector2(i * width, 0);
                rect.anchorMax = new Vector2((i + 1) * width, 1);
                rect.offsetMin = new Vector2(20, 20);  // DOBRADO
                rect.offsetMax = new Vector2(-20, -20);  // DOBRADO

                var text = textGO.AddComponent<Text>();
                text.text = texts[i];
                text.fontSize = isHeader ? 36 : 40;  // DOBRADO: 18->36, 20->40
                text.color = isHeader ? Color.black : Color.white;  // Header preto, dados branco
                text.alignment = TextAnchor.MiddleLeft;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        private static string[] GetHeadersForCategory(string category)
        {
            return category switch
            {
                "businesses" => new[] { "Nome", "Tipo", "Receita", "Satisfação", "Status" },
                "warehouses" => new[] { "Nome", "Veículos", "Recebendo de", "Enviando para", "Status" },
                "private_residences" => new[] { "Nome", "Endereço", "Conforto", "Moradores", "Status" },
                "headquarters" => new[] { "Nome", "Tipo", "Receita", "Satisfação", "Status" },
                "properties" => new[] { "Nome", "Tipo", "Valor", "Status", "Ações" },
                _ => new[] { "Nome", "Tipo", "Info 1", "Info 2", "Status" }
            };
        }

        private static string[] GetValuesForRow(SimpleTableRowData data, string category)
        {
            return category switch
            {
                "businesses" => new[] { data.Name, data.Type, data.Value1, data.Value2, data.Status },
                "warehouses" => new[] { data.Name, data.Value1, data.Value2, data.Value3, data.Status },
                "private_residences" => new[] { data.Name, data.Type, data.Value1, data.Value2, data.Status },
                "headquarters" => new[] { data.Name, data.Type, data.Value1, data.Value2, data.Status },
                "properties" => new[] { data.Name, data.Type, data.Value1, data.Status, "..." },
                _ => new[] { data.Name, data.Type, data.Value1, data.Value2, data.Status }
            };
        }

        private static void ClearCells()
        {
            foreach (var cell in _cells)
            {
                if (cell != null)
                    GameObject.Destroy(cell);
            }
            _cells.Clear();

            // Also clear header if exists
            if (_contentContainer != null)
            {
                var header = _contentContainer.transform.Find("Header");
                if (header != null)
                    GameObject.Destroy(header.gameObject);
            }
        }

        public static void Show()
        {
            if (_tableContainer != null)
                _tableContainer.SetActive(true);
        }

        public static void Hide()
        {
            if (_tableContainer != null)
                _tableContainer.SetActive(false);
        }

        public static void Destroy()
        {
            ClearCells();
            if (_tableContainer != null)
            {
                GameObject.Destroy(_tableContainer);
                _tableContainer = null;
            }
            _contentContainer = null;
        }
    }

    /// <summary>
    /// Data class for a table row
    /// </summary>
    public class SimpleTableRowData
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string Value1 { get; set; } = "";
        public string Value2 { get; set; } = "";
        public string Value3 { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
