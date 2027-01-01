using hellow_world_functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.DurableFunctions
{
    public static class OrderFulfillmentOrchestrator
    {
        private const string RefundApprovedEventName = "RefundApproved";

        [Function(nameof(OrderFulfillmentOrchestrator))]
        public static async Task<string> Run(
        [OrchestrationTrigger] TaskOrchestrationContext context,
        OrderFulfillmentRequest order)
        {
            var logger = context.CreateReplaySafeLogger(nameof(OrderFulfillmentOrchestrator));
            var entityId = new EntityInstanceId(nameof(InventoryItemEntity), order.SkuId);

            // 1. Activity: Verify payment
            var paymentOk = await context.CallActivityAsync<bool>(
                nameof(OrderActivitiesAndStarter.VerifyPaymentActivity),
                order);

            if (!paymentOk)
                return $"Order {order.OrderId} failed: payment declined.";

            // 2. Entity: Atomically reserve inventory
            var reserved = await context.Entities.CallEntityAsync<bool>(
                entityId,
                nameof(InventoryItemEntity.Reserve),
                new ReserveStockRequest(order.OrderId, order.Quantity));

            if(!reserved)
            {
                return await WaitForApprovalAndRefundAsync(context, logger, order, "InsufficientStock");
            }

            // 3. Sub-Orchestrator per shipment leg (fan-out / fan-in)
            try
            {
                var legTasks = order.ShipmentLegs.Select(leg =>
                context.CallSubOrchestratorAsync<ShipmentLegResult>(
                    nameof(ShipmentLegSubOrchestrator),
                    leg));

                var results = await Task.WhenAll(legTasks);

                logger.LogInformation("Order {OrderId} fulfilled across {Count} legs.", order.OrderId, results.Length);
                return $"Order {order.OrderId} fulfilled.";
            }
            catch(Exception ex)
            {
                logger.LogWarning(ex, "Shipment failed for {OrderId}; compensating.", order.OrderId);

                // Compensating actions: release entity reservation + refund
                await context.Entities.CallEntityAsync(
                    entityId,
                    nameof(InventoryItemEntity.Release),
                    new ReserveStockRequest(order.OrderId, order.Quantity));

                return await WaitForApprovalAndRefundAsync(context, logger, order, "InsufficientStock");
            }
        }

        [Function(nameof(ShipmentLegSubOrchestrator))]
        public static async Task<ShipmentLegResult> ShipmentLegSubOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context,
        ShipmentLegRequest leg)
        {
            var trackingNumber = await context.CallActivityAsync<string>(
                nameof(OrderActivitiesAndStarter.GenerateShippingLabelActivity),
                leg);

            await context.CallActivityAsync(nameof(OrderActivitiesAndStarter.RegisterTrackingActivity), trackingNumber);

            return new ShipmentLegResult(leg.LegId, trackingNumber);
        }

        private static async Task<string> WaitForApprovalAndRefundAsync(
        TaskOrchestrationContext context,
        ILogger logger,
        OrderFulfillmentRequest order,
        string reason)
        {
            logger.LogInformation(
            "Waiting for external event '{EventName}' before RefundPaymentActivity for {OrderId} ({Reason}).",
            RefundApprovedEventName,
            order.OrderId,
            reason);

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            //Wait for an external event to approve the refund before calling the RefundPaymentActivity
            var approvalTask = context.WaitForExternalEvent<bool>(RefundApprovedEventName);

            var timeoutTask = context.CreateTimer(context.CurrentUtcDateTime.AddMinutes(10), timeoutCts.Token);

            var winner = await Task.WhenAny(approvalTask, timeoutTask);

            if (winner == approvalTask)
            {
                timeoutCts.Cancel();
                var approved = await approvalTask;

                if (!approved)
                {
                    logger.LogWarning("Refund rejected via external event for {OrderId}.", order.OrderId);
                    return $"Order {order.OrderId} failed ({reason}): refund rejected.";
                }
            }
            else
            {
                logger.LogWarning("Refund approval timed out for {OrderId}; skipping automatic refund.", order.OrderId);
                return $"Order {order.OrderId} failed ({reason}): refund approval timed out.";
            }

            await context.CallActivityAsync(nameof(OrderActivitiesAndStarter.RefundPaymentActivity), order);
            return $"Order {order.OrderId} failed ({reason}): refund completed.";
        }
    }
}
