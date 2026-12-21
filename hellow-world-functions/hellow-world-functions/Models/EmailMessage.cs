using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Models
{
    public class EmailMessage
    {
        public string From { get; set; } = "billing@saasplatform.com";
        public string To { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime QueuedAtUtc { get; set; } = DateTime.UtcNow;
        public string PlanTier { get; set; } = string.Empty;
    }
}
