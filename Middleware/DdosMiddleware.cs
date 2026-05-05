using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BankingApp.Middleware;

public class DdosMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(100);
    private readonly ILogger<DdosMiddleware> _logger;

    public DdosMiddleware(RequestDelegate next, ILogger<DdosMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!await _semaphore.WaitAsync(TimeSpan.FromSeconds(5)))
        {
            _logger.LogWarning("Concurrency limit exceeded, rejecting request");
            context.Response.StatusCode = 503;
            await context.Response.WriteAsync("Server busy, please try later.");
            return;
        }

        try
        {
            await _next(context);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
