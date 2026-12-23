using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace hellow_world_functions.Models
{
    /// <summary>
    /// Represents a parsed row from sales-report.csv with validation rules.
    /// </summary>
    public class SalesRecord
    {
        [Required(ErrorMessage = "OrderId is required.")]
        [RegularExpression(@"^ORD-\d{4,}$", ErrorMessage = "OrderId must match format ORD-XXXX.")]
        public string OrderId { get; set; } = string.Empty;

        [Required(ErrorMessage = "CustomerEmail is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string CustomerEmail { get; set; } = string.Empty;

        [Range(0.01, 1_000_000, ErrorMessage = "Amount must be greater than zero.")]
        public decimal Amount { get; set; }

        [Range(1, 10_000, ErrorMessage = "Quantity must be between 1 and 10,000.")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "OrderDate is required.")]
        public DateTime OrderDate { get; set; }
    }
}
