using Google.Protobuf.Compiler;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json.Serialization;
using FromBodyAttribute = Microsoft.Azure.Functions.Worker.Http.FromBodyAttribute;

namespace hellow_world_functions.Functions;

public class Function1
{
    private readonly ILogger<Function1> _logger;
    private readonly IConfiguration _configuration;

    public Function1(ILogger<Function1> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    [Function("httpget")]
    public IActionResult GetRun([HttpTrigger(AuthorizationLevel.Function, "get")]
          HttpRequest req,
           string name)
    {
        var returnValue = string.IsNullOrEmpty(name)
            ? "Hello, World."
            : $"Hello, {name}.";

        var externalAPI = _configuration["ExternalApi:BaseUrl"] ?? "External API base URL not configured.";

        _logger.LogInformation($"C# HTTP trigger function processed a request for {returnValue}.");

        throw new Exception("An error occurred while processing the request.");

        return new OkObjectResult(returnValue);
    }

    [Function("httppost")]
    public IActionResult PostRun([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req,
            [FromBody] Person person)
    {
        _logger.LogInformation($"C# HTTP POST trigger function processed a request for url {req.Body}");

        if (string.IsNullOrEmpty(person.Name) | string.IsNullOrEmpty(person.Age.ToString()) | person.Age == 0)
        {
            _logger.LogInformation("C# HTTP POST trigger function processed a request with no name/age provided.");
            return new BadRequestObjectResult("Please provide both name and age in the request body.");
        }

        var returnValue = $"Hello, {person.Name}! You are {person.Age} years old.";

        _logger.LogInformation($"C# HTTP POST trigger function processed a request for {person.Name} who is {person.Age} years old.");
        return new OkObjectResult(returnValue);
    }

    public record Person([property: JsonPropertyName("name")] string Name, [property: JsonPropertyName("age")] int Age);
}