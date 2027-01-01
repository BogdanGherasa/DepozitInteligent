
using System;
using System.Collections.Generic;
using UnityEngine;

// Tipurile de sarcini
public enum TaskType
{
    Receive,
    Ship
}

// Starile robotului
public enum RobotState
{
    Idle,
    ToPickup,
    Loading,
    ToDropoff,
    Unloading,
    ToDock
}

// Sarcina de transport
public class TransportTask
{
    public int Id;
    public int OrderId;
    public TaskType Type;
    public string ProductId;
    public int Quantity;
    public int Priority;
    public Vector2Int PickupCell;
    public Vector2Int DropCell;
}

// P1 - Harta depozitului
public interface IWarehouseMap
{
    IReadOnlyList<Vector2Int> GetExits(Vector2Int cell);

    int GetIntersectionId(Vector2Int cell);

    IReadOnlyList<Vector2Int> ReceivingCells { get; }

    IReadOnlyList<Vector2Int> ShippingCells { get; }

    IReadOnlyList<Vector2Int> DockCells { get; }
}

// P1 - Inventarul
public interface IInventory
{
    bool TryReserveStock(string productId, int quantity);

    bool TryReserveSpace(string productId, int quantity);

    Vector2Int GetAccessCell(string productId);

    void CommitPick(TransportTask task);

    void CommitStore(TransportTask task);
}

// P2 - Robotii
public interface IRobot
{
    int Id { get; }

    RobotState State { get; }

    bool IsAvailable { get; }

    float DistanceMeters { get; }

    int EstimateSteps(Vector2Int target);

    void Assign(TransportTask task);

    event Action<IRobot, TransportTask> TaskCompleted;
}

// P3 - Controlul simularii
public interface ITickable
{
    void Tick(float dt);

    void ResetSimulation();
}
