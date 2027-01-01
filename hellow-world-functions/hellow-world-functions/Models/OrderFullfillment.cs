using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Models
{
    public sealed record ShipmentLegRequest(string LegId, string WarehouseId, string Carrier);

    public sealed record OrderFulfillmentRequest(
        string OrderId,
        string CustomerEmail,
        string SkuId,
        int Quantity,
        decimal Amount,
        List<ShipmentLegRequest> ShipmentLegs
    );

    public sealed record ReserveStockRequest(string OrderId, int Quantity);
    public sealed record ShipmentLegResult(string LegId, string TrackingNumber);
}
