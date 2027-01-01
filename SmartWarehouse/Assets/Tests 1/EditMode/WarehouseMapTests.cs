
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class WarehouseMapTests
{
    // Test 1: Verify default warehouse configuration
    [Test]
    public void DefaultLayout_HasCorrectDimensions()
    {
        LayoutConfig config = new LayoutConfig();
        WarehouseMap map = new WarehouseMap(config);

        Assert.AreEqual(24, map.Width);
        Assert.AreEqual(12, map.Height);
        Assert.AreEqual(60, map.RackCells.Count);
        Assert.AreEqual(240, config.TotalStorageSlots);
        Assert.AreEqual(12, map.DockCells.Count);
        Assert.AreEqual(2, map.ReceivingCells.Count);
        Assert.AreEqual(2, map.ShippingCells.Count);
    }

    // Test 2: Every walkable cell must be reachable
    [TestCase(5, 6)]
    [TestCase(6, 5)]
    public void AllWalkableCells_AreReachable(
        int rackBlocks, int rackLength)
    {
        LayoutConfig config = new LayoutConfig
        {
            RackBlocks = rackBlocks,
            RackLength = rackLength
        };

        WarehouseMap map = new WarehouseMap(config);

        List<Vector2Int> walkableCells = new();

        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                if (map.IsWalkable(cell))
                    walkableCells.Add(cell);
            }
        }

        Assert.That(walkableCells.Count, Is.GreaterThan(0));

        foreach (Vector2Int start in walkableCells)
        {
            HashSet<Vector2Int> visited =
                BreadthFirstSearch(map, start);

            Assert.AreEqual(
                walkableCells.Count,
                visited.Count,
                $"Not all cells are reachable from {start}"
            );
        }
    }

    // Test 3: Every rack must have an accessible aisle
    [Test]
    public void AllRacks_HaveAccessCells()
    {
        WarehouseMap map =
            new WarehouseMap(new LayoutConfig());

        foreach (Vector2Int rack in map.RackCells)
        {
            Vector2Int access =
                map.GetRackAccessCell(rack);

            Assert.IsTrue(
                map.IsWalkable(access),
                $"Rack {rack} has no accessible aisle."
            );
        }
    }

    // Test 4: Exits must lead to adjacent walkable cells
    [Test]
    public void AllExits_AreValid()
    {
        WarehouseMap map =
            new WarehouseMap(new LayoutConfig());

        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                Vector2Int cell = new Vector2Int(x, y);

                foreach (Vector2Int exit in map.GetExits(cell))
                {
                    Assert.IsTrue(map.IsWalkable(cell));
                    Assert.IsTrue(map.IsWalkable(exit));

                    int distance =
                        Mathf.Abs(cell.x - exit.x) +
                        Mathf.Abs(cell.y - exit.y);

                    Assert.AreEqual(1, distance);
                }
            }
        }
    }

    // Test 5: Invalid layouts must be rejected
    [Test]
    public void InvalidLayout_IsRejected()
    {
        LayoutConfig config = new LayoutConfig
        {
            RackBlocks = 2,
            RackLength = 3
        };

        Assert.IsFalse(config.Validate(out _));

        Assert.Throws<System.ArgumentException>(
            () => new WarehouseMap(config)
        );
    }

    // Breadth-First Search
    private HashSet<Vector2Int> BreadthFirstSearch(
        WarehouseMap map,
        Vector2Int start)
    {
        HashSet<Vector2Int> visited = new();
        Queue<Vector2Int> queue = new();

        visited.Add(start);
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            foreach (Vector2Int next in map.GetExits(current))
            {
                if (visited.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return visited;
    }
}
