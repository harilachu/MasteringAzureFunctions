using hellow_world_functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;

namespace hellow_world_functions.Functions;

public class NoteChangeTrigger
{
    private readonly ILogger<NoteChangeTrigger> _logger;
    private readonly IHttpClientFactory httpClientFactory;

    public NoteChangeTrigger(ILogger<NoteChangeTrigger> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        this.httpClientFactory = httpClientFactory;
    }

    [Function("NoteChangeTrigger")]
    public async Task Run([CosmosDBTrigger(
            databaseName: "NotesDb",
            containerName: "notes",
            Connection = "CosmosDbConnection",
        LeaseContainerName = "leases",
        CreateLeaseContainerIfNotExists = true)] IReadOnlyList<NoteDocument> notes,
        CancellationToken cancellationToken)
    {
        if (notes is null || notes.Count == 0)
        {
            return;
        }

        _logger.LogInformation("Cosmos DB trigger received {Count} note(s).", notes.Count);

        var client = httpClientFactory.CreateClient("InternalTranslateApi");

        foreach (var note in notes)
        {
            if (string.IsNullOrWhiteSpace(note.Text))
            {
                _logger.LogWarning("Skipping note {NoteId}: empty text.", note.Id);
                continue;
            }

            var payload = new TranslateRequest(
                NoteId: note.Id,
                UserId: note.UserId,
                Text: note.Text,
                TargetLanguage: string.IsNullOrWhiteSpace(note.TargetLanguage) ? "en" : note.TargetLanguage
            );

            // Empty relative URI posts directly to the configured BaseAddress (TranslateFunctionUrl)
            using var response = await client.PostAsJsonAsync(string.Empty, payload, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError(
                    "Translation HTTP call failed for note {NoteId}. Status: {StatusCode}, Body: {Body}",
                    note.Id, response.StatusCode, errorBody);
                response.EnsureSuccessStatusCode();
            }

            _logger.LogInformation("Successfully queued translation for note {NoteId} -> {Lang}.",
                note.Id, payload.TargetLanguage);
        }
    }
}
