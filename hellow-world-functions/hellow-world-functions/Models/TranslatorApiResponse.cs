using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace hellow_world_functions.Models
{
    // Minimal DTOs matching Azure AI Translator v3 REST response
    public sealed class TranslatorApiResponse
    {
        [JsonPropertyName("detectedLanguage")]
        public DetectedLanguageInfo? DetectedLanguage { get; set; }

        [JsonPropertyName("translations")]
        public List<TranslationItem> Translations { get; set; } = [];
    }

    public sealed class DetectedLanguageInfo
    {
        [JsonPropertyName("language")]
        public string Language { get; set; } = string.Empty;

        [JsonPropertyName("score")]
        public double Score { get; set; }
    }

    public sealed class TranslationItem
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
    }
}
