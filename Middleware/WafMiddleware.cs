using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BankingApp.Middleware;

public class WafMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<WafMiddleware> _logger;
    private static readonly string[] SqlPatterns = { "' OR '1'='1", "'; DROP TABLE", " UNION SELECT " };
    private static readonly string[] XssPatterns = { "<script", "javascript:", "onerror=" };

    public WafMiddleware(RequestDelegate next, ILogger<WafMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var query = context.Request.QueryString.Value;
        if (ContainsMalicious(query))
        {
            _logger.LogWarning("WAF blocked malicious query: {Query}", query);
            context.Response.StatusCode = 403;
            await context.Response.WriteAsync("Request blocked by WAF");
            return;
        }

        if (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method))
        {
            context.Request.EnableBuffering();
            var body = await new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true).ReadToEndAsync();
            context.Request.Body.Position = 0;

            if (ContainsMalicious(body))
            {
                _logger.LogWarning("WAF blocked malicious body: {Body}", body);
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("Request blocked by WAF");
                return;
            }
        }

        await _next(context);
    }

    private bool ContainsMalicious(string? input)
    {
        if (string.IsNullOrEmpty(input)) return false;
        foreach (var pattern in SqlPatterns)
            if (input.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        foreach (var pattern in XssPatterns)
            if (input.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
