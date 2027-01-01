using System;
using UnityEngine;

[Serializable]
public class Product
{
    public string Id { get; }
    public string Name { get; }

    public int Quantity { get; internal set; }

    public int RackId { get; }
    public int Level { get; }

    public Vector2Int RackCell { get; }

    public int ReservedStock { get; internal set; }
    public int ReservedSpace { get; internal set; }

    public int ShipmentsInTransit { get; internal set; }

    public string Location => $"R{RackId}-N{Level}";

    public int AvailableStock =>
        Quantity - ReservedStock;

    public int AvailableSpace =>
        LayoutConfig.MaxQuantityPerProduct
        - Quantity - ReservedSpace;

    public bool HasPendingWork =>
        ReservedStock > 0 ||
        ReservedSpace > 0 ||
        ShipmentsInTransit > 0;

    public Product(
        string id,
        string name,
        int quantity,
        int rackId,
        int level,
        Vector2Int rackCell)
    {
        Id = id;
        Name = name;
        Quantity = quantity;

        RackId = rackId;
        Level = level;
        RackCell = rackCell;
    }
}
