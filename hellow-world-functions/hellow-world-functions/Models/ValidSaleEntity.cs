using Azure;
using Azure.Data.Tables;
using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Models
{
    /// <summary>
    /// Azure Table Entity storing valid sales records.
    /// </summary>
    public class ValidSaleEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = "Sales";
        public string RowKey { get; set; } = string.Empty; // OrderId
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public string CustomerEmail { get; set; } = string.Empty;
        public double Amount { get; set; } // Table Storage uses double, not decimal
        public int Quantity { get; set; }
        public DateTime OrderDate { get; set; }
        public string SourceFile { get; set; } = string.Empty;
    }
}
