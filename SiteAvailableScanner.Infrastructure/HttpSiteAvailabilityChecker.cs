using SiteAvailableScanner.Application;
using System.Diagnostics;
using SiteAwaliableScanner.Domain;

namespace SiteAvailableScanner.Infrastructure;

public class HttpSiteAvailabilityChecker : IRequest
{
    private const int Attempts = 3;
    private const int MinSuccessfulAttempts = 2;
    private const int SlowThresholdMs = 1000;

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan DelayBetweenAttempts = TimeSpan.FromMilliseconds(250);

    private readonly HttpClient _http;

    public HttpSiteAvailabilityChecker(HttpClient httpClient)
    {
        _http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<SiteAvailableReport> MakeRequestsToSiteAsync(
        Site site,
        CancellationToken cancellationToken = default)
    {
        if (site is null)
            throw new ArgumentNullException(nameof(site));

        if (!Uri.TryCreate(site.SiteName, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                "Site.Url должен быть абсолютным http/https URL.",
                nameof(site));
        }

        var results = new List<(bool Ok, TimeSpan Duration, int LatencyMs)>(Attempts);

        for (var i = 0; i < Attempts; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            results.Add(await ProbeAsync(uri, cancellationToken));

            if (i < Attempts - 1 && DelayBetweenAttempts > TimeSpan.Zero)
                await Task.Delay(DelayBetweenAttempts, cancellationToken);
        }

        var successLatencies = results
            .Where(x => x.Ok)
            .Select(x => x.LatencyMs)
            .OrderBy(x => x)
            .ToArray();

        var last = results[^1];

        var median = successLatencies.Length == 0
            ? last.LatencyMs
            : Median(successLatencies);

        var status = successLatencies.Length < MinSuccessfulAttempts
            ? AvailableStatus.unavailable
            : median > SlowThresholdMs
                ? AvailableStatus.slowed
                : AvailableStatus.available;

        var averageTicks = (long)results.Average(x => (double)x.Duration.Ticks);

        return new SiteAvailableReport
        {
            Site = site,
            LastCheck = new SiteCheck
            {
                Status = status,
                Time = TimeSpan.FromTicks(averageTicks),
                Ping = median
            },
            checkPeriod = site.CheckPeriod
        };
    }

    private async Task<(bool Ok, TimeSpan Duration, int LatencyMs)> ProbeAsync(
        Uri uri,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(RequestTimeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);

            using var response = await _http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cts.Token);

            sw.Stop();

            return (
                response.IsSuccessStatusCode,
                sw.Elapsed,
                ToMs(sw.Elapsed));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return (false, sw.Elapsed, ToMs(sw.Elapsed));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            sw.Stop();
            return (false, sw.Elapsed, ToMs(sw.Elapsed));
        }
    }

    private static int Median(int[] sorted)
    {
        var middle = sorted.Length / 2;

        return sorted.Length % 2 == 1
            ? sorted[middle]
            : (int)Math.Round((sorted[middle - 1] + sorted[middle]) / 2.0);
    }

    private static int ToMs(TimeSpan value)
    {
        if (value.TotalMilliseconds <= 0)
            return 0;

        if (value.TotalMilliseconds >= int.MaxValue)
            return int.MaxValue;

        return (int)value.TotalMilliseconds;
    }
}