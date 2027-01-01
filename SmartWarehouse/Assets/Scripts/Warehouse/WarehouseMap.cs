
using System;
using System.Collections.Generic;
using UnityEngine;

public enum WarehouseCellType
{
    Blocked,
    Aisle,
    Rack,
    Intersection,
    Dock,
    Receiving,
    Shipping
}

public class WarehouseMap : IWarehouseMap
{
    private readonly WarehouseCellType[,] cells;
    private readonly int[,] intersectionIds;

    private readonly Dictionary<Vector2Int, List<Vector2Int>> exits
        = new();

    private readonly List<Vector2Int> rackCells = new();
    private readonly List<Vector2Int> receivingCells = new();
    private readonly List<Vector2Int> shippingCells = new();
    private readonly List<Vector2Int> dockCells = new();

    public int Width { get; }
    public int Height { get; }

    public IReadOnlyList<Vector2Int> RackCells => rackCells;
    public IReadOnlyList<Vector2Int> ReceivingCells => receivingCells;
    public IReadOnlyList<Vector2Int> ShippingCells => shippingCells;
    public IReadOnlyList<Vector2Int> DockCells => dockCells;

    public WarehouseMap(LayoutConfig config)
    {
        if (config == null)
            throw new ArgumentNullException(nameof(config));

        if (!config.Validate(out string error))
            throw new ArgumentException(error);

        Width = config.Width;
        Height = config.Height;

        cells = new WarehouseCellType[Width, Height];
        intersectionIds = new int[Width, Height];

        InitializeCells();
        GenerateAisles(config);
        GenerateRacks(config);
        GenerateIntersections(config);
        GenerateLaneExits(config);
        GenerateDocks();
        GenerateStations(config);
    }

    // Initialize the grid
    private void InitializeCells()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                cells[x, y] = WarehouseCellType.Blocked;
                intersectionIds[x, y] = -1;
            }
        }
    }

    // Generate horizontal and vertical aisles
    private void GenerateAisles(LayoutConfig config)
    {
        int[] horizontalRows =
        {
            1, 2, Height - 3, Height - 2
        };

        foreach (int y in horizontalRows)
        {
            for (int x = 1; x < Width - 1; x++)
            {
                cells[x, y] = WarehouseCellType.Aisle;
            }
        }

        for (int i = 0; i <= config.RackBlocks; i++)
        {
            int leftLane = 1 + i * 4;
            int rightLane = leftLane + 1;

            for (int y = 1; y < Height - 1; y++)
            {
                cells[leftLane, y] = WarehouseCellType.Aisle;
                cells[rightLane, y] = WarehouseCellType.Aisle;
            }
        }
    }

    // Generate rack positions
    private void GenerateRacks(LayoutConfig config)
    {
        for (int block = 0; block < config.RackBlocks; block++)
        {
            int startX = 3 + block * 4;

            for (int row = 0; row < config.RackLength; row++)
            {
                for (int column = 0; column < 2; column++)
                {
                    Vector2Int position = new(
                        startX + column,
                        3 + row
                    );

                    cells[position.x, position.y] =
                        WarehouseCellType.Rack;

                    rackCells.Add(position);
                }
            }
        }
    }

    // Generate 2x2 intersections
    private void GenerateIntersections(LayoutConfig config)
    {
        int intersectionId = 0;

        for (int i = 0; i <= config.RackBlocks; i++)
        {
            int x = 1 + i * 4;

            SetIntersection(x, 1, intersectionId++);
            SetIntersection(x, Height - 3, intersectionId++);
        }
    }

    private void SetIntersection(int x, int y, int id)
    {
        for (int dx = 0; dx < 2; dx++)
        {
            for (int dy = 0; dy < 2; dy++)
            {
                cells[x + dx, y + dy] =
                    WarehouseCellType.Intersection;

                intersectionIds[x + dx, y + dy] = id;
            }
        }
    }

    // Generate permitted one-way movements
    private void GenerateLaneExits(LayoutConfig config)
    {
        int[] horizontalRows =
        {
            1, 2, Height - 3, Height - 2
        };

        foreach (int y in horizontalRows)
        {
            int direction =
                (y == 1 || y == Height - 3) ? -1 : 1;

            for (int x = 1; x < Width - 1; x++)
            {
                AddExit(
                    new Vector2Int(x, y),
                    new Vector2Int(x + direction, y)
                );
            }
        }

        for (int i = 0; i <= config.RackBlocks; i++)
        {
            int leftLane = 1 + i * 4;
            int rightLane = leftLane + 1;

            for (int y = 1; y < Height - 1; y++)
            {
                AddExit(
                    new Vector2Int(leftLane, y),
                    new Vector2Int(leftLane, y + 1)
                );

                AddExit(
                    new Vector2Int(rightLane, y),
                    new Vector2Int(rightLane, y - 1)
                );
            }
        }
    }

    // Generate robot parking spaces
    private void GenerateDocks()
    {
        for (int y = 3; y < Height - 3; y++)
        {
            AddDock(
                new Vector2Int(0, y),
                new Vector2Int(1, y)
            );

            AddDock(
                new Vector2Int(Width - 1, y),
                new Vector2Int(Width - 2, y)
            );
        }
    }

    private void AddDock(Vector2Int dock, Vector2Int access)
    {
        cells[dock.x, dock.y] = WarehouseCellType.Dock;

        dockCells.Add(dock);

        AddExit(access, dock);
        AddExit(dock, access);
    }

    // Generate receiving and shipping stations
    private void GenerateStations(LayoutConfig config)
    {
        for (int i = 0; i < config.ShippingStations; i++)
        {
            int x = (2 * i + 1) * (Width - 4)
                / (2 * config.ShippingStations) + 2;

            AddStation(x, 0, 1, -1,
                WarehouseCellType.Shipping,
                shippingCells);
        }

        for (int i = 0; i < config.ReceivingStations; i++)
        {
            int x = (2 * i + 1) * (Width - 4)
                / (2 * config.ReceivingStations);

            AddStation(x, Height - 1, Height - 2, 1,
                WarehouseCellType.Receiving,
                receivingCells);
        }
    }

    private void AddStation(
        int x,
        int y,
        int accessRow,
        int direction,
        WarehouseCellType type,
        List<Vector2Int> stations)
    {
        Vector2Int entry = new(x - direction, y);
        Vector2Int center = new(x, y);
        Vector2Int exit = new(x + direction, y);

        cells[entry.x, entry.y] = WarehouseCellType.Aisle;
        cells[center.x, center.y] = type;
        cells[exit.x, exit.y] = WarehouseCellType.Aisle;

        stations.Add(center);

        AddExit(new Vector2Int(entry.x, accessRow), entry);
        AddExit(entry, center);
        AddExit(center, exit);
        AddExit(exit, new Vector2Int(exit.x, accessRow));
    }

    // Register a permitted movement
    private void AddExit(Vector2Int from, Vector2Int to)
    {
        if (!IsWalkable(from) || !IsWalkable(to))
            return;

        if (!exits.TryGetValue(from, out var neighbors))
        {
            neighbors = new List<Vector2Int>();
            exits.Add(from, neighbors);
        }

        if (!neighbors.Contains(to))
            neighbors.Add(to);
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < Width &&
               cell.y >= 0 && cell.y < Height;
    }

    public WarehouseCellType GetCellType(Vector2Int cell)
    {
        if (!IsInside(cell))
            return WarehouseCellType.Blocked;

        return cells[cell.x, cell.y];
    }

    public bool IsWalkable(Vector2Int cell)
    {
        WarehouseCellType type = GetCellType(cell);

        return type != WarehouseCellType.Blocked &&
               type != WarehouseCellType.Rack;
    }

    // IWarehouseMap implementation
    public IReadOnlyList<Vector2Int> GetExits(Vector2Int cell)
    {
        if (exits.TryGetValue(cell, out var neighbors))
            return neighbors;

        return Array.Empty<Vector2Int>();
    }

    public int GetIntersectionId(Vector2Int cell)
    {
        if (!IsInside(cell))
            return -1;

        return intersectionIds[cell.x, cell.y];
    }

    // Return the aisle next to a rack
    public Vector2Int GetRackAccessCell(Vector2Int rack)
    {
        if (GetCellType(rack) != WarehouseCellType.Rack)
            throw new ArgumentException("Invalid rack position.");

        if (rack.x % 4 == 3)
            return rack + Vector2Int.left;

        return rack + Vector2Int.right;
    }

    // Convert grid coordinates to Unity world coordinates
    public Vector3 GetWorldPosition(Vector2Int cell)
    {
        return new Vector3(
            cell.x * LayoutConfig.CellSize,
            0f,
            cell.y * LayoutConfig.CellSize
        );
    }
}
