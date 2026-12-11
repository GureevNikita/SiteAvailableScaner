using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.ValueObjects;

using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;


public class HttpSiteProbe : ISiteProbe
{
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Рекомендуется передавать HttpClient из IHttpClientFactory
    /// с Timeout = Timeout.InfiniteTimeSpan: таймаутом управляет сам probe.
    /// (Если у клиента свой, более короткий Timeout, он тоже будет корректно
    /// распознан как FailureReason.Timeout.)
    /// </summary>
    public HttpSiteProbe(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<ProbeOutcome> ProbeAsync(
        Uri url,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);

        if (!url.IsAbsoluteUri ||
            (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Only absolute http/https URLs are supported.", nameof(url));
        }

        if (timeout <= TimeSpan.Zero && timeout != Timeout.InfiniteTimeSpan)
            throw new ArgumentOutOfRangeException(nameof(timeout), "Timeout must be positive.");

        cancellationToken.ThrowIfCancellationRequested();

        var checkedAt = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            // ResponseHeadersRead: не скачиваем тело, замеряем время до получения заголовков.
            using var response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token)
                .ConfigureAwait(false);

            stopwatch.Stop();

            // Любой полученный HTTP-ответ — это не сетевая ошибка.
            // Решение, считать ли код (404, 500...) сбоем, принимает вышестоящая логика.
            return new ProbeOutcome(
                checkedAt,
                stopwatch.Elapsed,
                statusCode: (int)response.StatusCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Отмена инициирована вызывающим кодом — это не результат проверки.
            throw;
        }
        catch (OperationCanceledException)
        {
            // Сработал наш таймаут (или таймаут самого HttpClient).
            stopwatch.Stop();
            return Failure(checkedAt, stopwatch.Elapsed, FailureReason.Timeout);
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            return Failure(checkedAt, stopwatch.Elapsed, MapException(ex));
        }
        catch (AuthenticationException)
        {
            stopwatch.Stop();
            return Failure(checkedAt, stopwatch.Elapsed, FailureReason.TlsError);
        }
        catch (IOException)
        {
            // Обрыв/некорректные данные при чтении ответа.
            stopwatch.Stop();
            return Failure(checkedAt, stopwatch.Elapsed, FailureReason.InvalidResponse);
        }
    }

    private static ProbeOutcome Failure(DateTimeOffset checkedAt, TimeSpan elapsed, FailureReason reason)
        => new(checkedAt, elapsed, statusCode: null, networkFailure: reason);

    private static FailureReason MapException(HttpRequestException ex)
    {
        // .NET 8+: типизированная причина ошибки
        switch (ex.HttpRequestError)
        {
            case HttpRequestError.NameResolutionError:
                return FailureReason.DnsResolutionFailed;

            case HttpRequestError.ConnectionError:
                return FailureReason.ConnectionFailed;

            case HttpRequestError.SecureConnectionError:
                return FailureReason.TlsError;

            case HttpRequestError.InvalidResponse:
            case HttpRequestError.ResponseEnded:
            case HttpRequestError.HttpProtocolError:
                return FailureReason.InvalidResponse;
        }

        // Фолбэк: анализируем цепочку внутренних исключений
        for (Exception? inner = ex.InnerException; inner is not null; inner = inner.InnerException)
        {
            switch (inner)
            {
                case AuthenticationException:
                    return FailureReason.TlsError;

                case SocketException se when se.SocketErrorCode is
                    SocketError.HostNotFound or
                    SocketError.TryAgain or
                    SocketError.NoData:
                    return FailureReason.DnsResolutionFailed;

                case SocketException:
                    return FailureReason.ConnectionFailed;

                case IOException:
                    return FailureReason.InvalidResponse;
            }
        }

        return FailureReason.ConnectionFailed;
    }
}