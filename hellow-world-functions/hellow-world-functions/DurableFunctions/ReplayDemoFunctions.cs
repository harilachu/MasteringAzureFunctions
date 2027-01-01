using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.DurableFunctions
{
    public sealed class ReplayDemoFunctions(ILogger<ReplayDemoFunctions> logger)
    {
        [Function(nameof(StartReplayDemo))]
        public async Task<HttpResponseData> StartReplayDemo(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "replay-demo")] HttpRequestData req,
        [DurableClient] DurableTaskClient client)
        {
            var instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(ReplayDemoOrchestrator),
            "ORDER-101");

            return await client.CreateCheckStatusResponseAsync(req, instanceId);
        }

        [Function(nameof(ReplayDemoOrchestrator))]
        public static async Task<string> ReplayDemoOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context,
        string orderId)

        {
            var replaySafeLogger = context.CreateReplaySafeLogger(nameof(ReplayDemoOrchestrator));

            // 1. Runs on every replay (not an Activity) -> watch for duplicate log lines
            replaySafeLogger.LogInformation(
                "[ORCHESTRATOR] Start/Replay | Instance={InstanceId} | IsReplaying={IsReplaying} | Order={OrderId}",
                context.InstanceId,
                context.IsReplaying,
                orderId);

            // 2. Activity 1: Executed once, then replayed from history
            var step1 = await context.CallActivityAsync<string>(nameof(StepOneActivity), orderId);

            replaySafeLogger.LogInformation(
            "[ORCHESTRATOR] After Step 1 | IsReplaying={IsReplaying} | Result={Result}",
            context.IsReplaying,
            step1);

            // 3. Activity 2: Executed once, then replayed from history
            var step2 = await context.CallActivityAsync<string>(nameof(StepTwoActivity), step1);

            replaySafeLogger.LogInformation(
            "[ORCHESTRATOR] Completed | IsReplaying={IsReplaying} | Final={Result}",
            context.IsReplaying,
            step2);

            return step2;

        }

        [Function(nameof(StepOneActivity))]
        public string StepOneActivity([ActivityTrigger] string orderId)
        {
            // Executes ONLY once (persisted in history table)
            logger.LogInformation("[ACTIVITY 1] Executing for {OrderId}...", orderId);
            Thread.Sleep(TimeSpan.FromSeconds(60)); // Demo-only pause to observe Running state
            return $"{orderId}-VALIDATED";
        }

        [Function(nameof(StepTwoActivity))]
        public string StepTwoActivity([ActivityTrigger] string input)
        {
            // Executes ONLY once (persisted in history table)
            logger.LogInformation("[ACTIVITY 2] Executing for {Input}...", input);
            return $"{input}-CHARGED";
        }
    }
}
