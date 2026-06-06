#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BizManPlus.Data
{
    /// <summary>
    /// Collects real business data from the game
    /// Based on BizInsights.Data pattern
    /// </summary>
    public static class BusinessDataCollector
{
    public class BusinessInfo
    {
        public string Id = "";
        public string DisplayName = "";
        public string BusinessName = "";
        public string BusinessType = "";
        public string Address = "";
        public string Status = "";
        public float Revenue;
        public float OverallSatisfaction; // 0-1
        public float CustomerService;
        public float Pricing;
        public float Cleanliness;
        public float Facility;
        public int EmployeeCount;
    }

    public static List<BusinessInfo> Businesses { get; private set; } = new List<BusinessInfo>();
    
    public static int TotalBusinesses => Businesses.Count;

    public static void Collect(Action<string>? logger = null)
    {
        try
        {
            logger?.Invoke("[BizMan+ Data] Collecting business data...");
            Businesses.Clear();

            // Get SaveGameManager.Current directly (like BizInsights)
            var saveGameManagerType = FindType("SaveGameManager");
            logger?.Invoke($"[BizMan+ Data] SaveGameManager type: {(saveGameManagerType != null ? saveGameManagerType.FullName : "NULL")}");
            
            if (saveGameManagerType == null)
            {
                logger?.Invoke("[BizMan+ Data] SaveGameManager type not found");
                return;
            }

            var currentProperty = saveGameManagerType.GetProperty("Current", 
                BindingFlags.Public | BindingFlags.Static);
            logger?.Invoke($"[BizMan+ Data] Current property: {(currentProperty != null ? "FOUND" : "NULL")}");
            
            if (currentProperty == null)
            {
                logger?.Invoke("[BizMan+ Data] SaveGameManager.Current property not found");
                return;
            }

            var current = currentProperty.GetValue(null);
            logger?.Invoke($"[BizMan+ Data] Current value: {(current != null ? current.GetType().Name : "NULL")}");
            
            if (current == null)
            {
                logger?.Invoke("[BizMan+ Data] No current save loaded");
                return;
            }

            // Get BuildingRegistrations - try as property first, then as field
            var buildingRegistrationsProp = current.GetType()
                .GetProperty("BuildingRegistrations", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            logger?.Invoke($"[BizMan+ Data] BuildingRegistrations property: {(buildingRegistrationsProp != null ? "FOUND" : "NULL")}");
            
            object? buildingRegistrations = null;
            
            if (buildingRegistrationsProp != null)
            {
                buildingRegistrations = buildingRegistrationsProp.GetValue(current);
                logger?.Invoke($"[BizMan+ Data] BuildingRegistrations from property: {(buildingRegistrations != null ? buildingRegistrations.GetType().Name : "NULL")}");
            }
            else
            {
                // Try as field
                var buildingRegistrationsField = current.GetType()
                    .GetField("BuildingRegistrations", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                logger?.Invoke($"[BizMan+ Data] BuildingRegistrations field: {(buildingRegistrationsField != null ? "FOUND" : "NULL")}");
                
                if (buildingRegistrationsField != null)
                {
                    buildingRegistrations = buildingRegistrationsField.GetValue(current);
                    logger?.Invoke($"[BizMan+ Data] BuildingRegistrations from field: {(buildingRegistrations != null ? buildingRegistrations.GetType().Name : "NULL")}");
                }
                else
                {
                    logger?.Invoke("[BizMan+ Data] BuildingRegistrations not found as property or field");
                    var allProps = current.GetType().GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    var allFields = current.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    logger?.Invoke($"[BizMan+ Data] Properties count: {allProps.Length}");
                    logger?.Invoke($"[BizMan+ Data] Fields count: {allFields.Length}");
                    logger?.Invoke($"[BizMan+ Data] Properties: {string.Join(", ", allProps.Select(p => p.Name))}");
                    logger?.Invoke($"[BizMan+ Data] Fields: {string.Join(", ", allFields.Select(f => f.Name))}");
                    return;
                }
            }
            
            var buildingRegistrationsEnum = buildingRegistrations as IEnumerable<object>;
            if (buildingRegistrationsEnum == null)
            {
                logger?.Invoke("[BizMan+ Data] BuildingRegistrations is not IEnumerable<object>");
                return;
            }

            logger?.Invoke($"[BizMan+ Data] Found {buildingRegistrationsEnum.Count()} buildings");

            var ownedCount = 0;
            var extractedCount = 0;

            // Process each building like BizInsights
            foreach (var registration in buildingRegistrationsEnum)
            {
                try
                {
                    // Check BuildingOwnedByPlayer
                    var ownedByPlayer = registration.GetType()
                        .GetProperty("BuildingOwnedByPlayer", BindingFlags.Public | BindingFlags.Instance)
                        ?.GetValue(registration);
                    
                    if (ownedByPlayer == null || !(ownedByPlayer is bool b) || !b)
                        continue;

                    ownedCount++;

                    // Extract directly from registration (like BizInsights)
                    var business = ExtractBusinessInfo(registration, logger);
                    if (business != null)
                    {
                        Businesses.Add(business);
                        extractedCount++;
                    }
                }
                catch (Exception ex)
                {
                    logger?.Invoke($"[BizMan+ Data] Error processing building: {ex.Message}");
                }
            }

            logger?.Invoke($"[BizMan+ Data] Owned by player: {ownedCount}, Extracted: {extractedCount}");

            CalculateAggregates();
            logger?.Invoke($"[BizMan+ Data] Collected {Businesses.Count} businesses");
        }
        catch (Exception ex)
        {
            logger?.Invoke($"[BizMan+ Data] Collect failed: {ex.Message}");
        }
    }

    private static Type? FindType(string typeName)
    {
        try
        {
            // Search all loaded assemblies
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var type = assembly.GetType(typeName);
                if (type != null) return type;
            }
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static BusinessInfo? ExtractBusinessInfo(object registration, Action<string>? logger)
    {
        try
        {
            var info = new BusinessInfo
            {
                Id = registration.GetType().GetProperty("Guid", BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration)?.ToString() ?? "unknown"
            };

            // DisplayName - use GetDisplayName() method
            try
            {
                var getDisplayNameMethod = registration.GetType().GetMethod("GetDisplayName", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (getDisplayNameMethod != null)
                {
                    info.DisplayName = getDisplayNameMethod.Invoke(registration, null)?.ToString() ?? "-";
                }
                else
                {
                    info.DisplayName = "-";
                }
            }
            catch
            {
                info.DisplayName = "-";
            }

            // BusinessName
            try
            {
                info.BusinessName = registration.GetType().GetProperty("BusinessName", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration)?.ToString() ?? "-";
            }
            catch
            {
                info.BusinessName = "-";
            }

            // BusinessType - try to get from registration
            try
            {
                info.BusinessType = registration.GetType().GetProperty("BusinessType", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration)?.ToString() ?? "-";
            }
            catch
            {
                info.BusinessType = "-";
            }

            // Status - try to get status/operational state
            try
            {
                var status = registration.GetType().GetProperty("Status", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration)?.ToString();
                
                if (string.IsNullOrEmpty(status))
                {
                    // Try alternative field names
                    status = registration.GetType().GetProperty("OperationalState", 
                        BindingFlags.Public | BindingFlags.Instance)
                        ?.GetValue(registration)?.ToString();
                }
                
                info.Status = status ?? "-";
            }
            catch
            {
                info.Status = "-";
            }

            // Revenue - try to get financial data
            try
            {
                var revenue = registration.GetType().GetProperty("Revenue", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration);
                
                if (revenue != null)
                {
                    if (revenue is float f) info.Revenue = f;
                    else if (revenue is double d) info.Revenue = (float)d;
                    else if (revenue is int i) info.Revenue = (float)i;
                }
            }
            catch
            {
                info.Revenue = 0f;
            }

            // Address - StreetNumber + StreetName
            try
            {
                var streetNumber = registration.GetType().GetProperty("StreetNumber", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration)?.ToString() ?? "?";
                var streetName = registration.GetType().GetProperty("StreetName", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration)?.ToString() ?? "?";
                info.Address = $"{streetNumber} {streetName}";
            }
            catch
            {
                info.Address = "-";
            }

            // Satisfaction fields
            try
            {
                var satisfaction = registration.GetType().GetProperty("satisfaction", 
                    BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(registration);
                
                if (satisfaction != null)
                {
                    info.OverallSatisfaction = GetFloatProperty(satisfaction, "overall");
                    info.CustomerService = GetFloatProperty(satisfaction, "customerService");
                    info.Pricing = GetFloatProperty(satisfaction, "pricing");
                    info.Cleanliness = GetFloatProperty(satisfaction, "cleanliness");
                    info.Facility = GetFloatProperty(satisfaction, "facility");
                }
            }
            catch
            {
                // Leave as 0
            }

            // Employee count
            info.EmployeeCount = CountEmployees(registration);

            return info;
        }
        catch (Exception ex)
        {
            logger?.Invoke($"[BizMan+ Data] Error extracting info: {ex.Message}");
            return null;
        }
    }

    private static float GetFloatProperty(object obj, string propertyName)
    {
        try
        {
            var prop = obj.GetType().GetProperty(propertyName, 
                BindingFlags.Public | BindingFlags.Instance);
            if (prop == null) return 0f;

            var value = prop.GetValue(obj);
            if (value is float f) return f;
            if (value is double d) return (float)d;
            if (value is int i) return (float)i;
            return 0f;
        }
        catch
        {
            return 0f;
        }
    }

    private static int CountEmployees(object registration)
    {
        try
        {
            var employeeManager = registration.GetType().GetProperty("EmployeeManager", 
                BindingFlags.Public | BindingFlags.Instance)
                ?.GetValue(registration);
            
            if (employeeManager == null) return 0;

            var prop = employeeManager.GetType().GetProperty("Employees", 
                BindingFlags.Public | BindingFlags.Instance);
            if (prop == null) return 0;

            var employees = prop.GetValue(employeeManager);
            if (employees == null) return 0;

            var countProp = employees.GetType().GetProperty("Count");
            if (countProp != null)
            {
                var count = countProp.GetValue(employees);
                if (count is int i) return i;
            }

            return 0;
        }
        catch
        {
            return 0;
        }
    }

    private static void CalculateAggregates()
    {
        // No aggregates needed for now
    }

    /// <summary>
    /// Refresh data - call this periodically or when data changes
    /// </summary>
    public static void Refresh(Action<string>? logger = null)
    {
        Collect(logger);
    }
}
}
