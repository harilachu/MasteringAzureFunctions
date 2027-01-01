using Azure.Core.Serialization;
using Azure.Monitor.OpenTelemetry.Exporter;
using hellow_world_functions.Configuration;
using hellow_world_functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using OpenTelemetry;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

#region IHostApplicationBuilder
var builder = FunctionsApplication.CreateBuilder(args);

// 1. Configure how settings and secrets are loaded (replaces .ConfigureAppConfiguration)
builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// 2. Register ASP.NET Core integration (replaces .ConfigureFunctionsWebApplication)
builder.ConfigureFunctionsWebApplication();
//builder.Services
//    .AddApplicationInsightsTelemetryWorkerService();

// 3. Register Dependency Injection services & OpenTelemetry (replaces .ConfigureServices)
string? apiBaseUrl = builder.Configuration["ExternalApi:BaseUrl"];

// Named HttpClient for calling the internal HTTP Trigger
builder.Services.AddHttpClient("InternalTranslateApi", client =>
{
    var baseUrl = builder.Configuration["TranslateFunctionUrl"]
        ?? "http://localhost:7060/api/translate";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Named HttpClient for calling Azure AI Translator
builder.Services.AddHttpClient("AzureTranslator", client =>
{
    var endpoint = builder.Configuration["TranslatorEndpoint"]
        ?? "https://api.cognitive.microsofttranslator.com";
    var key = builder.Configuration["TranslatorKey"] ?? string.Empty;
    var region = builder.Configuration["TranslatorRegion"] ?? string.Empty;

    client.BaseAddress = new Uri(endpoint);
    client.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Key", key);
    if (!string.IsNullOrWhiteSpace(region))
    {
        client.DefaultRequestHeaders.Add("Ocp-Apim-Subscription-Region", region);
    }
});

// Swap InMemoryLedgerStore for a SQL/Cosmos transactional repository in production
builder.Services.AddSingleton<ILedgerStore, InMemoryLedgerStore>();

builder.Services.AddOptions<LibraryOptions>()
    .Bind(builder.Configuration.GetSection(LibraryOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient("InventoryClient", client =>
{
    if (!string.IsNullOrEmpty(apiBaseUrl))
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    }
});

builder.Services.AddScoped<IOrderProcessor, OrderProcessor>();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

// 4. Customize logging providers and log level filters (replaces .ConfigureLogging)
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Warning);

//5. Middleware registration 
// a. Always register global exception handling FIRST so it wraps everything downstream
builder.UseMiddleware<ExceptionHandlingMiddleware>();

// b. Register conditional middleware ONLY for HTTP-triggered functions
builder.UseWhen<CorrelationIdMiddleware>((context) =>
{
    return context.FunctionDefinition.InputBindings.Values
        .Any(b => b.Type.Equals("httpTrigger", StringComparison.OrdinalIgnoreCase));
});

//6.  Customize JSON serialization options for the entire application
builder.Services.Configure<JsonSerializerOptions>(jsonSerializerOptions =>
{
    jsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    jsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    jsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;

    // override the default value
    jsonSerializerOptions.PropertyNameCaseInsensitive = false;
});

//builder.Services.Configure<WorkerOptions>(workerOptions =>
//{
//    var settings = NewtonsoftJsonObjectSerializer.CreateJsonSerializerSettings();
//    settings.ContractResolver = new CamelCasePropertyNamesContractResolver();
//    settings.NullValueHandling = NullValueHandling.Ignore;

//    workerOptions.Serializer = new NewtonsoftJsonObjectSerializer(settings);
//});
var host = builder.Build();
host.Run();
#endregion

#region IHostBuilder
//var host = new HostBuilder()
//    // 1. Configure how settings and secrets are loaded
//    .ConfigureAppConfiguration((hostContext, config) =>
//    {
//        var env = hostContext.HostingEnvironment;

//        config
//            .SetBasePath(Directory.GetCurrentDirectory())
//            // Optional custom JSON config file
//            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
//            .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true, reloadOnChange: true)
//            // Always load environment variables (picks up local.settings.json & Azure App Settings)
//            .AddEnvironmentVariables();
//    })
//    // 2. Register the Azure Functions worker runtime (.ConfigureFunctionsWorkerDefaults() for Standard Functions HTTP Model)
//    .ConfigureFunctionsWebApplication() //for ASP.NET Core integration
//    // 3. Register Dependency Injection services and read configuration
//    .ConfigureServices((hostContext, services) =>
//    {
//        // Access configuration built in step 1 via hostContext.Configuration
//        string? apiBaseUrl = hostContext.Configuration["ExternalApi:BaseUrl"];

//        services.AddOpenTelemetry()
//             .UseFunctionsWorkerDefaults()
//             .UseAzureMonitorExporter();

//        // Register typed HTTP clients or custom business services
//        services.AddHttpClient("InventoryClient", client =>
//        {
//            if (!string.IsNullOrEmpty(apiBaseUrl))
//            {
//                client.BaseAddress = new Uri(apiBaseUrl);
//            }
//        });

//        services.AddScoped<IOrderProcessor, OrderProcessor>();
//    })
//    // 4. Customize logging providers and log level filters
//    .ConfigureLogging((hostContext, logging) =>
//    {
//        // Remove the default Application Insights rule that restricts logs to Warning or above
//        logging.Services.Configure<LoggerFilterOptions>(options =>
//        {
//            LoggerFilterRule? defaultRule = options.Rules.FirstOrDefault(rule =>
//                rule.ProviderName == "Microsoft.Extensions.Logging.ApplicationInsights.ApplicationInsightsLoggerProvider");

//            if (defaultRule is not null)
//            {
//                options.Rules.Remove(defaultRule);
//            }
//        });

//        // Set minimum log levels
//        logging.SetMinimumLevel(LogLevel.Information);
//        logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Warning);
//    })
//    .Build();

//host.Run();
#endregion
