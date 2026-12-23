using Azure;
using Azure.Data.Tables;
using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Models
{
    /// <summary>
    /// Azure Table Entity storing the validation-errors.json report for a processed file.
    /// </summary>
    public class ValidationReportEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = "ValidationReport";
        public string RowKey { get; set; } = Guid.NewGuid().ToString();
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public string FileName { get; set; } = string.Empty;
        public int TotalRows { get; set; }
        public int ValidRows { get; set; }
        public int InvalidRows { get; set; }

        /// <summary>
        /// JSON payload matching validation-errors.json
        /// </summary>
        public string ErrorsJson { get; set; } = "[]";
    }

    /// <summary>
    /// Stores a single validation failure for reporting.
    /// </summary>
    public class RowValidationError
    {
        public int RowNumber { get; set; }
        public string RawData { get; set; } = string.Empty;
        public List<string> Errors { get; set; } = [];
    }
}
