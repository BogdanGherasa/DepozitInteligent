using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : IInventory, ITickable
{
    private readonly WarehouseMap map;
    private readonly int initialProductCount;

    private readonly Dictionary<string, Product> products =
        new Dictionary<string, Product>();

    private readonly Dictionary<int, Product> shipments =
        new Dictionary<int, Product>();

    private readonly bool[] occupiedSlots;

    private int nextProductId = 1;

    public event Action Changed;

    public IReadOnlyCollection<Product> Products =>
        products.Values;

    public int ProductCount => products.Count;

    public int TotalStorageSlots => occupiedSlots.Length;

    public int FreeStorageSlots =>
        TotalStorageSlots - ProductCount;

    public Inventory(WarehouseMap map, LayoutConfig config)
    {
        this.map = map;
        initialProductCount = config.InitialProductCount;

        occupiedSlots = new bool[
            map.RackCells.Count * LayoutConfig.RackLevels
        ];

        ResetSimulation();
    }

    // ==============================
    // PRODUCT GENERATION
    // ==============================

    private Product CreateProduct(
        string name, int quantity, int slot)
    {
        int rackIndex =
            slot / LayoutConfig.RackLevels;

        int level =
            slot % LayoutConfig.RackLevels + 1;

        string id = $"P{nextProductId:D3}";
        nextProductId++;

        Product product = new Product(
            id,
            name,
            quantity,
            rackIndex + 1,
            level,
            map.RackCells[rackIndex]
        );

        products.Add(id, product);
        occupiedSlots[slot] = true;

        return product;
    }

    // ==============================
    // PRODUCT MANAGEMENT
    // ==============================

    public bool TryGetProduct(
        string productId, out Product product)
    {
        product = null;

        return productId != null &&
            products.TryGetValue(productId, out product);
    }

    public bool TryAddProduct(
        string name,
        int quantity,
        out Product product)
    {
        product = null;

        if (string.IsNullOrWhiteSpace(name))
            return false;

        if (quantity < 0 ||
            quantity > LayoutConfig.MaxQuantityPerProduct)
        {
            return false;
        }

        for (int slot = 0;
             slot < occupiedSlots.Length;
             slot++)
        {
            if (occupiedSlots[slot])
                continue;

            product = CreateProduct(
                name.Trim(), quantity, slot);

            Changed?.Invoke();

            return true;
        }

        return false;
    }

    public bool TryDeleteProduct(string productId)
    {
        if (!TryGetProduct(productId, out Product product))
            return false;

        // Products with active tasks cannot be deleted
        if (product.HasPendingWork)
            return false;

        int slot =
            (product.RackId - 1) * LayoutConfig.RackLevels
            + product.Level - 1;

        occupiedSlots[slot] = false;

        products.Remove(productId);

        Changed?.Invoke();

        return true;
    }

    // ==============================
    // STOCK RESERVATION
    // ==============================

    public bool TryReserveStock(
        string productId, int quantity)
    {
        if (!TryGetProduct(productId, out Product product))
            return false;

        if (quantity <= 0 ||
            quantity > product.AvailableStock)
        {
            return false;
        }

        product.ReservedStock += quantity;

        Changed?.Invoke();

        return true;
    }

    public bool TryReserveSpace(
        string productId, int quantity)
    {
        if (!TryGetProduct(productId, out Product product))
            return false;

        if (quantity <= 0 ||
            quantity > product.AvailableSpace)
        {
            return false;
        }

        product.ReservedSpace += quantity;

        Changed?.Invoke();

        return true;
    }

    // Release a reservation if an order is rejected
    public bool ReleaseReservation(
        TaskType type,
        string productId,
        int quantity)
    {
        if (!TryGetProduct(productId, out Product product))
            return false;

        if (quantity <= 0)
            return false;

        if (type == TaskType.Ship)
        {
            if (quantity > product.ReservedStock)
                return false;

            product.ReservedStock -= quantity;
        }
        else if (type == TaskType.Receive)
        {
            if (quantity > product.ReservedSpace)
                return false;

            product.ReservedSpace -= quantity;
        }
        else
        {
            return false;
        }

        Changed?.Invoke();

        return true;
    }

    // ==============================
    // ROBOT INTERACTION
    // ==============================

    public Vector2Int GetAccessCell(string productId)
    {
        if (!TryGetProduct(productId, out Product product))
        {
            throw new KeyNotFoundException(
                $"Product {productId} does not exist.");
        }

        return map.GetRackAccessCell(product.RackCell);
    }

    public void CommitPick(TransportTask task)
    {
        if (task == null ||
            task.Type != TaskType.Ship ||
            task.Quantity <= 0 ||
            !TryGetProduct(task.ProductId, out Product product))
        {
            throw new InvalidOperationException(
                "Invalid shipping task.");
        }

        if (task.Quantity > product.ReservedStock ||
            task.Quantity > product.Quantity ||
            shipments.ContainsKey(task.Id))
        {
            throw new InvalidOperationException(
                "Invalid stock reservation or duplicate pickup.");
        }

        product.Quantity -= task.Quantity;
        product.ReservedStock -= task.Quantity;

        product.ShipmentsInTransit++;

        shipments.Add(task.Id, product);

        Changed?.Invoke();
    }

    public void CommitStore(TransportTask task)
    {
        if (task == null ||
            task.Type != TaskType.Receive ||
            task.Quantity <= 0 ||
            !TryGetProduct(task.ProductId, out Product product))
        {
            throw new InvalidOperationException(
                "Invalid receiving task.");
        }

        if (task.Quantity > product.ReservedSpace ||
            product.Quantity + task.Quantity >
                LayoutConfig.MaxQuantityPerProduct)
        {
            throw new InvalidOperationException(
                "Invalid storage reservation.");
        }

        product.Quantity += task.Quantity;
        product.ReservedSpace -= task.Quantity;

        Changed?.Invoke();
    }

    // Called after the robot finishes a shipping task
    public void CompleteTask(TransportTask task)
    {
        if (task == null || task.Type != TaskType.Ship)
            return;

        if (shipments.TryGetValue(task.Id, out Product product))
        {
            product.ShipmentsInTransit--;

            shipments.Remove(task.Id);

            Changed?.Invoke();
        }
    }

    // ==============================
    // SIMULATION CONTROL
    // ==============================

    public void Tick(float dt)
    {
        // Inventory changes are event-driven.
    }

    public void ResetSimulation()
    {
        products.Clear();
        shipments.Clear();

        Array.Clear(
            occupiedSlots, 0, occupiedSlots.Length);

        nextProductId = 1;

        System.Random random = new System.Random(42);

        for (int i = 0; i < initialProductCount; i++)
        {
            CreateProduct(
                $"Product {i + 1:D3}",
                random.Next(
                    1,
                    LayoutConfig.MaxQuantityPerProduct + 1),
                i
            );
        }

        Changed?.Invoke();
    }
}
