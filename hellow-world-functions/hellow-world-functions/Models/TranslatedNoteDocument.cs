using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace hellow_world_functions.Models
{
    // Document written to the 'Translated' container
    public sealed class TranslatedNoteDocument
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("originalNoteId")]
        public string OriginalNoteId { get; set; } = string.Empty;

        [JsonPropertyName("userId")]
        public string UserId { get; set; } = string.Empty;

        [JsonPropertyName("originalText")]
        public string OriginalText { get; set; } = string.Empty;

        [JsonPropertyName("detectedLanguage")]
        public string DetectedLanguage { get; set; } = string.Empty;

        [JsonPropertyName("confidenceScore")]
        public double ConfidenceScore { get; set; }

        [JsonPropertyName("targetLanguage")]
        public string TargetLanguage { get; set; } = string.Empty;

        [JsonPropertyName("translatedText")]
        public string TranslatedText { get; set; } = string.Empty;

        [JsonPropertyName("translatedAtUtc")]
        public DateTime TranslatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
