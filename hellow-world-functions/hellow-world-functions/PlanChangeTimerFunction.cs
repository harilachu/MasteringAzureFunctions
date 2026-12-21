using hellow_world_functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System;

namespace hellow_world_functions;

public class PlanChangeTimerFunction
{
    private readonly ILogger _logger;

    public PlanChangeTimerFunction(ILoggerFactory loggerFactory)
    {
        _logger = loggerFactory.CreateLogger<PlanChangeTimerFunction>();
    }

    [Function("PlanChangeTimerFunction")]
    public TimerMultiOutput Run([TimerTrigger("0 */1 * * * *")] TimerInfo myTimer,
        [BlobInput("templates/plan-change.txt", Connection = "AzureWebJobsStorage")] string emailTemplateBody)
    {
        _logger.LogInformation("Timer trigger executed at: {Now}", DateTime.UtcNow);
        _logger.LogInformation("Next timer schedule: {Next}", myTimer.ScheduleStatus?.Next.ToUniversalTime());

        if (string.IsNullOrWhiteSpace(emailTemplateBody))
        {
            _logger.LogWarning("Plan change template blob is empty. Skipping dispatch.");
            return new TimerMultiOutput();
        }

        // Construct the POCO for the Storage Queue
        var emailPayload = new EmailMessage
        {
            From = "no-reply@yourcompany.com",
            To = "customer@example.com",
            Subject = "Important Update: Details About Your Plan Change",
            Body = emailTemplateBody,
            PlanTier = "Enterprise-v2",
            QueuedAtUtc = DateTime.UtcNow
        };

        return new TimerMultiOutput
        {
            QueueMessage = emailPayload,
            AuditLog = $"Dispatched to {emailPayload.To} at {emailPayload.QueuedAtUtc:O}"
        };
    }

    public class TimerMultiOutput
    {
        // Writes the serialized EmailMessage POCO directly to the Storage Queue
        [QueueOutput("email-dispatch-queue", Connection = "AzureWebJobsStorage")]
        public EmailMessage? QueueMessage { get; set; }

        // Second output binding: archives a processed copy / audit log to Blob Storage
        [BlobOutput("audit-logs/last-dispatched.txt", Connection = "AzureWebJobsStorage")]
        public string? AuditLog { get; set; }
    }
}