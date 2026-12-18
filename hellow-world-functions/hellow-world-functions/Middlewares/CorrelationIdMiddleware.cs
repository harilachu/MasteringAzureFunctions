using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

public sealed class CorrelationIdMiddleware(ILogger<CorrelationIdMiddleware> logger)
    : IFunctionsWorkerMiddleware
{
    private const string HeaderName = "X-Correlation-ID";

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        //var requestData = await context.GetHttpRequestDataAsync();
        //string correlationId = Guid.NewGuid().ToString();

        //if (requestData is not null &&
        //    requestData.Headers.TryGetValues(HeaderName, out var values))
        //{
        //    correlationId = values.FirstOrDefault() ?? correlationId;
        //}

        //// Store in FunctionContext.Items so downstream functions/services can read it
        //context.Items[HeaderName] = correlationId;

        //using (logger.BeginScope(new Dictionary<string, object> { [HeaderName] = correlationId }))
        //{
        //    await next(context);
        //}

        //// Stamp the correlation ID onto the outgoing HTTP response
        //var responseData = context.GetHttpResponseData();
        //if (responseData is not null)
        //{
        //    responseData.Headers.Add(HeaderName, correlationId);
        //}

        var httpContext = context.GetHttpContext();

        if (httpContext is null)
        {
            await next(context);
            return;
        }

        // 1. Read incoming correlation ID or generate a new one
        string correlationId = httpContext.Request.Headers.TryGetValue(HeaderName, out var values)
            && !string.IsNullOrWhiteSpace(values.FirstOrDefault())
                ? values.First()!
                : Guid.NewGuid().ToString();

        // 2. Make it accessible to functions & downstream services
        context.Items[HeaderName] = correlationId;
        httpContext.TraceIdentifier = correlationId;

        // 3. Hook into OnStarting BEFORE next(context) so headers aren't locked yet
        httpContext.Response.OnStarting(() =>
        {
            httpContext.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { [HeaderName] = correlationId }))
        {
            await next(context);
        }
    }
}