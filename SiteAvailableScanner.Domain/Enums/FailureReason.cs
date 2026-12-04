namespace SiteAvailableScanner.Domain.Enums;

public enum FailureReason
{
    Timeout = 0,
    DnsResolutionFailed = 1,
    ConnectionFailed = 2,
    TlsError = 3,
}