using hellow_world_functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.DurableFunctions
{
    public sealed class OrderActivitiesAndStarter(ILogger<OrderActivitiesAndStarter> logger)
    {
        [Function(nameof(StartOrderFulfillment))]
        public async Task<HttpResponseData> StartOrderFulfillment(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders/fulfill")] HttpRequestData req,
        [DurableClient] DurableTaskClient client)
        {
            var order = await req.ReadFromJsonAsync<OrderFulfillmentRequest>()
            ?? throw new ArgumentException("Invalid order payload.");

            var instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(OrderFulfillmentOrchestrator),
            order);

            return await client.CreateCheckStatusResponseAsync(req, instanceId);
        }

        // 1. Activity: Verify payment
        [Function(nameof(VerifyPaymentActivity))]
        public bool VerifyPaymentActivity([ActivityTrigger] OrderFulfillmentRequest order)
        {
            logger.LogInformation("Verifying payment {Amount} for {OrderId}", order.Amount, order.OrderId);
            return order.Amount > 0;
        }

        // 2. Activity: Refund payment
        [Function(nameof(RefundPaymentActivity))]
        public void RefundPaymentActivity([ActivityTrigger] OrderFulfillmentRequest order)
        => logger.LogInformation("Refunding order {OrderId}", order.OrderId);

        // 3. Activity: Generate shipping label
        [Function(nameof(GenerateShippingLabelActivity))]
        public string GenerateShippingLabelActivity([ActivityTrigger] ShipmentLegRequest leg)
        {
            logger.LogInformation("Generating label for leg {LegId} at {Warehouse}", leg.LegId, leg.WarehouseId);
            return $"TRK-{leg.Carrier}-{leg.LegId}";
        }

        // 4. Activity: Register tracking number
        [Function(nameof(RegisterTrackingActivity))]
        public void RegisterTrackingActivity([ActivityTrigger] string trackingNumber)
            => logger.LogInformation("Registered tracking {TrackingNumber}", trackingNumber);
    }
}
