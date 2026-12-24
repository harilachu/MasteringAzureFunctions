using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace hellow_world_functions.Models
{
    // Document read from the 'notes' container
    public sealed class NoteDocument
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;

        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("targetLanguage")]
        public string TargetLanguage { get; set; } = "en";
    }
}
