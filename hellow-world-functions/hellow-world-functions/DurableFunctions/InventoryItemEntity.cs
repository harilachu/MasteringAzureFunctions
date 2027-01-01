using hellow_world_functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Entities;
using Microsoft.Extensions.Logging;

namespace hellow_world_functions.DurableFunctions;

public sealed class InventoryState
{
    public int AvailableQty { get; set; } = 100;
    public int ReservedQty { get; set; }
    public Dictionary<string, int> Reservations { get; set; } = new();
}

public class InventoryItemEntity : TaskEntity<InventoryState>
{
    public bool Reserve(ReserveStockRequest req)
    {
        if (State.Reservations.ContainsKey(req.OrderId))
            return true; // Idempotent retry

        if (State.AvailableQty < req.Quantity)
            return false;

        State.AvailableQty -= req.Quantity;
        State.ReservedQty += req.Quantity;
        State.Reservations[req.OrderId] = req.Quantity;
        return true;
    }

    public void Release(ReserveStockRequest req)
    {
        if (!State.Reservations.Remove(req.OrderId, out var qty))
            return;

        State.ReservedQty -= qty;
        State.AvailableQty += qty;
    }

    public int GetAvailable() => State.AvailableQty;

    [Function(nameof(InventoryItemEntity))]
    public static Task Run([EntityTrigger] TaskEntityDispatcher dispatcher)
        => dispatcher.DispatchAsync<InventoryItemEntity>();
}