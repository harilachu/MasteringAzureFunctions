using hellow_world_functions.Configuration;
using hellow_world_functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace hellow_world_functions.Functions;

public class GetBooksFunction
{
    private readonly ILogger<GetBooksFunction> _logger;
    private readonly IOptionsSnapshot<LibraryOptions> libraryOptions;

    public GetBooksFunction(ILogger<GetBooksFunction> logger, IOptionsSnapshot<LibraryOptions> libraryOptions
        )
    {
        _logger = logger;
        this.libraryOptions = libraryOptions;
    }

    [Function("GetBooksFunction")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequest req,
        CancellationToken hostCancellationToken)
    {

        // Combine host shutdown token + client HTTP disconnect token
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            hostCancellationToken,
            req.HttpContext.RequestAborted);

        var cancellationToken = linkedCts.Token;

        var options = libraryOptions.Value;
        _logger.LogInformation("Fetching books with MaxResults={Max}, Genre={Genre}",
            options.MaxResults, options.DefaultGenreFilter);

        try
        {
            var books = await ExecuteWithRetryAsync(
                operation: (ct) => RetrieveAndTransformBooks(options, ct),
                retryOptions: options.Retry,
                cancellationToken: cancellationToken);

            return new OkObjectResult(new
            {
                AppliedConfig = new
                {
                    options.MaxResults,
                    options.DefaultGenreFilter,
                    options.IncludeOutOfStock,
                    options.Retry
                },
                Count = books.Count,
                Data = books
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("GetBooks request was cancelled by the client or host shutdown.");
            return new StatusCodeResult(StatusCodes.Status499ClientClosedRequest);
        }
    }

    private async Task<List<Book>> RetrieveAndTransformBooks(LibraryOptions options, CancellationToken cancellationToken)
    {
        //throw new Exception("Failed to retrieve books");
        
        IEnumerable<Book> query = BookCatalog.Books;

        // 1. Filter by stock status
        if (!options.IncludeOutOfStock)
        {
            query = query.Where(b => b.InStock);
        }

        // 2. Filter by genre if configured
        if (!string.IsNullOrWhiteSpace(options.DefaultGenreFilter))
        {
            query = query.Where(b =>
                b.Genre.Equals(options.DefaultGenreFilter, StringComparison.OrdinalIgnoreCase));
        }

        // 3. Apply title prefix manipulation & result limit
        var results = new List<Book>();

        foreach (var book in query.Take(options.MaxResults))
        {
            // Pattern 1: Check for cancellation before processing each item
            if (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Cancellation requested after processing {Count} books. Performing cleanup...",
                    results.Count);
                cancellationToken.ThrowIfCancellationRequested();
            }

            // Simulate async I/O (e.g., DB or external API call) that respects CancellationToken
            await Task.Delay(500, cancellationToken);

            results.Add(book with { Title = $"{options.TitlePrefix}{book.Title}" });
        }

        return results;
    }

    private async Task<T> ExecuteWithRetryAsync<T>(Func<CancellationToken, Task<T>> operation, RetryOptions retryOptions, CancellationToken cancellationToken)
    {
        int attempt = 0;

        while (true)
        {
            // Fail fast before starting a new attempt
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                attempt++;
                return await operation(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Never retry on cancellation — rethrow immediately
                _logger.LogWarning("Retry loop aborted due to cancellation on attempt {Attempt}.", attempt);
                throw;
            }
            catch (Exception ex) when (attempt <= retryOptions.MaxRetryAttempts)
            {
                int delay = retryOptions.UseExponentialBackoff
                    ? retryOptions.DelayMilliseconds * (int)Math.Pow(2, attempt - 1)
                    : retryOptions.DelayMilliseconds;

                _logger.LogWarning(ex,
                    "Attempt {Attempt} failed. Retrying in {Delay}ms...", attempt, delay);

                await Task.Delay(delay);
            }
        }
    }
}