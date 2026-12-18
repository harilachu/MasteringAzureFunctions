using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace hellow_world_functions.Configuration
{
    public class LibraryOptions
    {
        public const string SectionName = "Library";

        [Range(1, 50)]
        public int MaxResults { get; set; } = 10;

        public string? DefaultGenreFilter { get; set; }

        public bool IncludeOutOfStock { get; set; }

        public string TitlePrefix { get; set; } = string.Empty;

        public RetryOptions Retry { get; set; } = new();
    }

    public class RetryOptions
    {
        [Range(0, 10)]
        public int MaxRetryAttempts { get; set; } = 3;

        [Range(100, 10000)]
        public int DelayMilliseconds { get; set; } = 250;

        public bool UseExponentialBackoff { get; set; } = true;
    }
}
