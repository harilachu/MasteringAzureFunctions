using System;
using System.Collections.Generic;
using System.Text;

namespace hellow_world_functions.Models
{
    // Payload sent from CosmosDBTrigger -> HttpTrigger
    public sealed record TranslateRequest(
        string NoteId,
        string UserId,
        string Text,
        string TargetLanguage
    );
}
