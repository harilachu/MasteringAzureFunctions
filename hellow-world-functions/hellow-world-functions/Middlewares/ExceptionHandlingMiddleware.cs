using System.Net;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

public sealed class ExceptionHandlingMiddleware(ILogger<ExceptionHandlingMiddleware> logger)
    : IFunctionsWorkerMiddleware
{
    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception in invocation {InvocationId}", context.InvocationId);

            var requestData = await context.GetHttpRequestDataAsync();
            if (requestData is not null)
            {
                var errorResponse = requestData.CreateResponse(HttpStatusCode.InternalServerError);

                //await errorResponse.WriteAsJsonAsync(new
                //{
                //    error = "An unexpected error occurred.",
                //    invocationId = context.InvocationId
                //});

                errorResponse.Headers.Add("Content-Type", "application/json; charset=utf-8");
                var payload = JsonSerializer.Serialize(new
                {
                    error = "An unexpected error occurred.",
                    invocationId = context.InvocationId
                });
                //var payload = Newtonsoft.Json.JsonConvert.SerializeObject(new
                //{
                //    error = "An unexpected error occurred.",
                //    invocationId = context.InvocationId
                //});
                
                await errorResponse.WriteStringAsync(payload);
                context.GetInvocationResult().Value = errorResponse;
            }
        }
    }
}
