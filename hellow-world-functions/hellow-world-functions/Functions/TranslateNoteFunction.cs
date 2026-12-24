using hellow_world_functions.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace hellow_world_functions.Functions;

public class TranslateNoteFunction
{
    private readonly ILogger<TranslateNoteFunction> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public TranslateNoteFunction(ILogger<TranslateNoteFunction> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    [Function("TranslateNoteFunction")]
    public async Task<TranslateNoteOutput> Run([HttpTrigger(AuthorizationLevel.Function,  "post", Route = "translate")] HttpRequest req,
        CancellationToken cancellationToken)
    {
        var request = await JsonSerializer.DeserializeAsync<TranslateRequest>(
             req.Body,
             new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
             cancellationToken);

        if (request is null || string.IsNullOrWhiteSpace(request.Text))
        {
            return new TranslateNoteOutput
            {
                HttpResponse = new BadRequestObjectResult("Invalid payload. 'text' is required.")
            };
        }

        var translatorClient = _httpClientFactory.CreateClient("AzureTranslator");
        var route = $"/translate?api-version=3.0&to={Uri.EscapeDataString(request.TargetLanguage)}";
        var apiBody = new[] { new { Text = request.Text } };

        using var apiResponse = await translatorClient.PostAsJsonAsync(route, apiBody, cancellationToken);
        apiResponse.EnsureSuccessStatusCode();

        var results = await apiResponse.Content.ReadFromJsonAsync<List<TranslatorApiResponse>>(cancellationToken);
        var firstResult = results?.FirstOrDefault();
        var translation = firstResult?.Translations.FirstOrDefault();

        if (translation is null)
        {
            _logger.LogError("Empty translation returned for note {NoteId}.", request.NoteId);
            return new TranslateNoteOutput
            {
                HttpResponse = new StatusCodeResult(StatusCodes.Status502BadGateway)
            };
        }

        var enrichedDoc = new TranslatedNoteDocument
        {
            Id = $"{request.NoteId}-{request.TargetLanguage}",
            OriginalNoteId = request.NoteId,
            UserId = request.UserId,
            OriginalText = request.Text,
            DetectedLanguage = firstResult?.DetectedLanguage?.Language ?? "unknown",
            ConfidenceScore = firstResult?.DetectedLanguage?.Score ?? 0.0,
            TargetLanguage = request.TargetLanguage,
            TranslatedText = translation.Text,
            TranslatedAtUtc = DateTime.UtcNow
        };

        return new TranslateNoteOutput
        {
            TranslatedDocument = enrichedDoc,
            HttpResponse = new OkObjectResult(enrichedDoc)
        };
    }
}

public sealed class TranslateNoteOutput
{
    [CosmosDBOutput(
        databaseName: "NotesDb",
        containerName: "translated",
        Connection = "CosmosDbConnection",
        CreateIfNotExists = true,
        PartitionKey = "/targetLanguage")]
    public TranslatedNoteDocument? TranslatedDocument { get; set; }

    [HttpResult]
    public IActionResult HttpResponse { get; set; } = new OkResult();
}