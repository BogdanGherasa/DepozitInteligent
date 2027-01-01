using System.Linq;
using NUnit.Framework;

public class InventoryTests
{
    private LayoutConfig config;
    private WarehouseMap map;
    private Inventory inventory;

    [SetUp]
    public void Setup()
    {
        config = new LayoutConfig();
        map = new WarehouseMap(config);
        inventory = new Inventory(map, config);
    }

    // Test 1: Initial inventory
    [Test]
    public void InitialInventory_HasCorrectCapacity()
    {
        Assert.AreEqual(200, inventory.ProductCount);
        Assert.AreEqual(240, inventory.TotalStorageSlots);
        Assert.AreEqual(40, inventory.FreeStorageSlots);

        foreach (Product product in inventory.Products)
        {
            Assert.That(product.Quantity, Is.InRange(1, 100));
        }
    }

    // Test 2: Unique product IDs and locations
    [Test]
    public void Products_HaveUniqueIdsAndLocations()
    {
        int uniqueIds = inventory.Products
            .Select(p => p.Id)
            .Distinct()
            .Count();

        int uniqueLocations = inventory.Products
            .Select(p => p.Location)
            .Distinct()
            .Count();

        Assert.AreEqual(200, uniqueIds);
        Assert.AreEqual(200, uniqueLocations);
    }

    // Test 3: Adding a product
    [Test]
    public void AddProduct_UpdatesInventory()
    {
        bool result = inventory.TryAddProduct(
            "Test Product", 50, out Product product);

        Assert.IsTrue(result);
        Assert.IsNotNull(product);
        Assert.AreEqual(201, inventory.ProductCount);
        Assert.AreEqual(39, inventory.FreeStorageSlots);
        Assert.AreEqual(50, product.Quantity);
    }

    // Test 4: Deleting a product
    [Test]
    public void DeleteProduct_ReleasesStorageSlot()
    {
        bool result = inventory.TryDeleteProduct("P001");

        Assert.IsTrue(result);
        Assert.AreEqual(199, inventory.ProductCount);
        Assert.AreEqual(41, inventory.FreeStorageSlots);

        Assert.IsFalse(
            inventory.TryGetProduct("P001", out _));
    }

    // Test 5: Prevent storage overflow
    [Test]
    public void FullInventory_RejectsNewProduct()
    {
        for (int i = 0; i < 40; i++)
        {
            Assert.IsTrue(
                inventory.TryAddProduct(
                    $"Extra Product {i}", 10, out _));
        }

        Assert.AreEqual(240, inventory.ProductCount);

        Assert.IsFalse(
            inventory.TryAddProduct(
                "Overflow Product", 10, out _));
    }

    // Test 6: Stock reservation
    [Test]
    public void ReserveStock_PreventsOverbooking()
    {
        Product product = CreateTestProduct(80);

        Assert.IsTrue(
            inventory.TryReserveStock(product.Id, 30));

        Assert.AreEqual(80, product.Quantity);
        Assert.AreEqual(30, product.ReservedStock);
        Assert.AreEqual(50, product.AvailableStock);

        Assert.IsFalse(
            inventory.TryReserveStock(product.Id, 51));
    }

    // Test 7: Space reservation
    [Test]
    public void ReserveSpace_PreventsOverflow()
    {
        Product product = CreateTestProduct(80);

        Assert.IsTrue(
            inventory.TryReserveSpace(product.Id, 15));

        Assert.AreEqual(15, product.ReservedSpace);
        Assert.AreEqual(5, product.AvailableSpace);

        Assert.IsFalse(
            inventory.TryReserveSpace(product.Id, 6));
    }

    // Test 8: Robot picks up a product
    [Test]
    public void CommitPick_ReducesPhysicalStock()
    {
        Product product = CreateTestProduct(80);

        inventory.TryReserveStock(product.Id, 30);

        TransportTask task = CreateTask(
            product, TaskType.Ship, 30);

        inventory.CommitPick(task);

        Assert.AreEqual(50, product.Quantity);
        Assert.AreEqual(0, product.ReservedStock);
        Assert.AreEqual(1, product.ShipmentsInTransit);
    }

    // Test 9: Robot stores a product
    [Test]
    public void CommitStore_IncreasesPhysicalStock()
    {
        Product product = CreateTestProduct(40);

        inventory.TryReserveSpace(product.Id, 25);

        TransportTask task = CreateTask(
            product, TaskType.Receive, 25);

        inventory.CommitStore(task);

        Assert.AreEqual(65, product.Quantity);
        Assert.AreEqual(0, product.ReservedSpace);
    }

    // Test 10: Prevent deletion during transport
    [Test]
    public void ProductWithPendingWork_CannotBeDeleted()
    {
        Product product = CreateTestProduct(80);

        inventory.TryReserveStock(product.Id, 20);

        Assert.IsFalse(
            inventory.TryDeleteProduct(product.Id));

        TransportTask task = CreateTask(
            product, TaskType.Ship, 20);

        inventory.CommitPick(task);

        Assert.IsFalse(
            inventory.TryDeleteProduct(product.Id));

        inventory.CompleteTask(task);

        Assert.IsTrue(
            inventory.TryDeleteProduct(product.Id));
    }

    // Test 11: Release reservations
    [Test]
    public void ReleaseReservation_RestoresAvailability()
    {
        Product product = CreateTestProduct(60);

        inventory.TryReserveStock(product.Id, 20);
        inventory.TryReserveSpace(product.Id, 15);

        Assert.IsTrue(
            inventory.ReleaseReservation(
                TaskType.Ship, product.Id, 20));

        Assert.IsTrue(
            inventory.ReleaseReservation(
                TaskType.Receive, product.Id, 15));

        Assert.AreEqual(60, product.AvailableStock);
        Assert.AreEqual(40, product.AvailableSpace);
    }

    // Test 12: Reset simulation
    [Test]
    public void ResetSimulation_RestoresInitialInventory()
    {
        int initialQuantity = inventory.Products
            .First(p => p.Id == "P001").Quantity;

        inventory.TryDeleteProduct("P001");

        Product product = CreateTestProduct(80);

        inventory.TryReserveStock(product.Id, 20);

        inventory.ResetSimulation();

        Assert.AreEqual(200, inventory.ProductCount);
        Assert.AreEqual(40, inventory.FreeStorageSlots);

        Assert.IsTrue(
            inventory.TryGetProduct(
                "P001", out Product restoredProduct));

        Assert.AreEqual(
            initialQuantity, restoredProduct.Quantity);

        Assert.IsFalse(
            inventory.TryGetProduct(product.Id, out _));

        foreach (Product item in inventory.Products)
        {
            Assert.AreEqual(0, item.ReservedStock);
            Assert.AreEqual(0, item.ReservedSpace);
            Assert.AreEqual(0, item.ShipmentsInTransit);
        }
    }

    // Helper: create a product with a known quantity
    private Product CreateTestProduct(int quantity)
    {
        bool result = inventory.TryAddProduct(
            "Test Product", quantity, out Product product);

        Assert.IsTrue(result);

        return product;
    }

    // Helper: create a transport task
    private TransportTask CreateTask(
        Product product,
        TaskType type,
        int quantity)
    {
        return new TransportTask
        {
            Id = 1,
            OrderId = 1,
            Type = type,
            ProductId = product.Id,
            Quantity = quantity,
            Priority = 1
        };
    }
}
