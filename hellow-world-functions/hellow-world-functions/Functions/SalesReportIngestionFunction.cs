// Default URL for triggering event grid function in the local environment.
// http://localhost:7071/runtime/webhooks/EventGrid?functionName={functionname}

using Azure.Data.Tables;
using Azure.Messaging;
using Azure.Messaging.EventGrid;
using CsvHelper;
using hellow_world_functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;

namespace hellow_world_functions.Functions;

public class SalesReportIngestionFunction
{
    private readonly ILogger<SalesReportIngestionFunction> _logger;

    public SalesReportIngestionFunction(ILogger<SalesReportIngestionFunction> logger)
    {
        _logger = logger;
    }

    [Function(nameof(SalesReportIngestionFunction))]
    public async Task ProcessSalesReport([EventGridTrigger] EventGridEvent eventGridEvent,

       // Binding expression {data.url} pulls the created blob URI from the Event Grid payload.
       // %ImportsStorageConnection% resolves the connection string from local.settings.json.
       [BlobInput("{data.url}", Connection = "ImportsStorageConnection")] Stream csvStream,

       // %ValidSalesTableName% and %ValidationReportTableName% load table names from local.settings.json
       [TableInput("%ValidSalesTableName%", Connection = "ImportsStorageConnection")] TableClient validSalesTable,
       [TableInput("%ValidationReportTableName%", Connection = "ImportsStorageConnection")] TableClient reportTable)
    {
        _logger.LogInformation("Event received: {EventType} | Subject: {Subject}", eventGridEvent.EventType, eventGridEvent.Subject);

        // Guard: Ensure we only process .csv files inside the configured imports container
        var containerName = Environment.GetEnvironmentVariable("ImportsContainerName") ?? "imports";
        if (!eventGridEvent.Subject.Contains($"/{containerName}/", StringComparison.OrdinalIgnoreCase) ||
            !eventGridEvent.Subject.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("Skipping non-matching blob: {Subject}", eventGridEvent.Subject);
            return;
        }

        var fileName = Path.GetFileName(eventGridEvent.Subject);
        var validEntities = new List<ValidSaleEntity>();
        var validationErrors = new List<RowValidationError>();
        int rowNumber = 1; // Row 1 is the header

        // CsvHelper 34.1.0 uses immutable CsvReaderOptions and parses Stream/UTF-8 directly
        var options = new CsvReaderOptions
        {
            HasHeader = true,
            TrimWhitespace = true,
            FormatProvider = CultureInfo.InvariantCulture
        };

        using var csv = CsvReader.Create(csvStream, options);

        // First Read() consumes the header row
        if (!csv.Read())
        {
            _logger.LogWarning("CSV file {FileName} is empty.", fileName);
            return;
        }

        while (csv.Read())
        {
            rowNumber++;

            var orderId = csv.GetString("OrderId").Trim();
            var email = csv.GetString("CustomerEmail").Trim();
            var amountRaw = csv.GetString("Amount").Trim();
            var qtyRaw = csv.GetString("Quantity").Trim();
            var dateRaw = csv.GetString("OrderDate").Trim();

            var rawLine = $"{orderId},{email},{amountRaw},{qtyRaw},{dateRaw}";

            var rowErrors = new List<string>();

            // 1. Parse raw fields manually so datatype mismatches don't abort the entire file
            if (!decimal.TryParse(amountRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
                rowErrors.Add($"Amount '{amountRaw}' is not a valid decimal number.");

            if (!int.TryParse(qtyRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity))
                rowErrors.Add($"Quantity '{qtyRaw}' is not a valid integer.");

            if (!DateTime.TryParse(dateRaw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var orderDate))
                rowErrors.Add($"OrderDate '{dateRaw}' is not a valid date.");

            // 2. Run Data Annotations validation on the POCO
            var record = new SalesRecord
            {
                OrderId = orderId,
                CustomerEmail = email,
                Amount = amount,
                Quantity = quantity,
                OrderDate = orderDate
            };

            var validationResults = new List<ValidationResult>();
            var context = new ValidationContext(record);
            Validator.TryValidateObject(record, context, validationResults, validateAllProperties: true);

            foreach (var vr in validationResults)
            {
                if (!string.IsNullOrWhiteSpace(vr.ErrorMessage) && !rowErrors.Contains(vr.ErrorMessage))
                {
                    rowErrors.Add(vr.ErrorMessage);
                }
            }

            if (rowErrors.Count > 0)
            {
                validationErrors.Add(new RowValidationError
                {
                    RowNumber = rowNumber,
                    RawData = rawLine,
                    Errors = rowErrors
                });
            }
            else
            {
                validEntities.Add(new ValidSaleEntity
                {
                    RowKey = record.OrderId,
                    CustomerEmail = record.CustomerEmail,
                    Amount = (double)record.Amount,
                    Quantity = record.Quantity,
                    OrderDate = DateTime.SpecifyKind(record.OrderDate, DateTimeKind.Utc),
                    SourceFile = fileName
                });
            }
        }

        // 4. Write valid rows to ValidSales table
        if (validEntities.Count > 0)
        {
            await validSalesTable.CreateIfNotExistsAsync();
            foreach (var entity in validEntities)
            {
                await validSalesTable.UpsertEntityAsync(entity);
            }
        }

        // 5. Write validation-errors.json report to ValidationReports table
        await reportTable.CreateIfNotExistsAsync();

        var errorsJson = JsonSerializer.Serialize(validationErrors, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        var reportEntity = new ValidationReportEntity
        {
            PartitionKey = fileName,
            RowKey = $"{DateTime.UtcNow:yyyyMMddHHmmssfff}",
            FileName = fileName,
            TotalRows = validEntities.Count + validationErrors.Count,
            ValidRows = validEntities.Count,
            InvalidRows = validationErrors.Count,
            ErrorsJson = errorsJson
        };

        await reportTable.AddEntityAsync(reportEntity);

        _logger.LogInformation(
            "Processed {FileName}: {ValidCount} valid, {InvalidCount} invalid.",
            fileName, validEntities.Count, validationErrors.Count);
    }
}