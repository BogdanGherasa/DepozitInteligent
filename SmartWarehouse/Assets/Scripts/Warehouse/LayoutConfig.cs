
using System;
using UnityEngine;

[Serializable]
public class LayoutConfig
{
    [Header("Warehouse Layout")]
    public int RackBlocks = 5;
    public int RackLength = 6;

    [Header("Stations")]
    public int ReceivingStations = 2;
    public int ShippingStations = 2;

    [Header("Robots")]
    public int RobotCount = 10;

    [Header("Inventory")]
    public int InitialProductCount = 200;

    // Fixed configuration
    public const float CellSize = 1f;
    public const int RackLevels = 4;
    public const int MaxQuantityPerProduct = 100;

    // Calculated dimensions
    public int Width => RackBlocks * 4 + 4;
    public int Height => RackLength + 6;

    // Calculated capacities
    public int TotalRacks => RackBlocks * 2 * RackLength;
    public int TotalStorageSlots => TotalRacks * RackLevels;
    public int TotalDockCells => RackLength * 2;

    public bool Validate(out string error)
    {
        if (RackBlocks <= 0 || RackLength <= 0)
        {
            error = "Invalid warehouse dimensions.";
            return false;
        }

        if (TotalRacks < 50)
        {
            error = "At least 50 racks are required.";
            return false;
        }

        if (ReceivingStations < 2 || ShippingStations < 2)
        {
            error = "At least 2 stations of each type are required.";
            return false;
        }

        if (ReceivingStations > RackBlocks ||
            ShippingStations > RackBlocks)
        {
            error = "Too many stations for this layout.";
            return false;
        }

        if (RobotCount < 5 || RobotCount > 10)
        {
            error = "Robot count must be between 5 and 10.";
            return false;
        }

        if (RobotCount > TotalDockCells)
        {
            error = "Not enough robot parking spaces.";
            return false;
        }

        if (InitialProductCount < 200 ||
            InitialProductCount > TotalStorageSlots)
        {
            error = "Invalid product count or insufficient storage.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}

