using System.Diagnostics;

namespace HappyHome.Api.Middleware;

public class PerformanceMiddleware(RequestDelegate next, ILogger<PerformanceMiddleware> logger)
{
    // Requests som tar längre än detta loggas som varningar.
    private const int TröskelvärdeMs = 500;

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();

        await next(context);

        sw.Stop();

        var elapsed = sw.ElapsedMilliseconds;
        var metod = context.Request.Method;
        var path = context.Request.Path;
        var statuskod = context.Response.StatusCode;

        if (elapsed >= TröskelvärdeMs)
            logger.LogWarning("LÅNGSAM REQUEST {Metod} {Path} → {Statuskod} på {Elapsed} ms",
                metod, path, statuskod, elapsed);
        else
            logger.LogInformation("Request {Metod} {Path} → {Statuskod} på {Elapsed} ms",
                metod, path, statuskod, elapsed);
    }
}
