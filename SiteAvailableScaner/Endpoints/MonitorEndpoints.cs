using SiteAvailableScaner.Contracts;
using SiteAvailableScanner.Application;

namespace SiteAvailableScaner.Endpoints;

public static class MonitorEndpoints
{
    public static void MapMonitorEndpoints(this IEndpointRouteBuilder app)
    {
        var monitors = app.MapGroup("/api/users/{userId:guid}/monitors");

        monitors.MapGet("/", async (Guid userId, SiteMonitorService service, CancellationToken ct) =>
        {
            var list = await service.GetMonitorListAsync(userId, ct);
            return Results.Ok(list.Select(MonitorResponse.From));
        });

        monitors.MapGet("/{monitorId:guid}",
            async (Guid userId, Guid monitorId, SiteMonitorService service, CancellationToken ct) =>
                (await service.GetMonitorAsync(userId, monitorId, ct)).ToHttp(MonitorResponse.From));

        monitors.MapPost("/",
            async (Guid userId, MonitorRequest request, SiteMonitorService service, CancellationToken ct) =>
            {
                var settings = request.ToSettings();
                if (settings.IsFailure)
                    return settings.Error.ToHttpError();

                var result = await service.CreateMonitorAsync(userId, settings.Value, ct);
                return result.IsSuccess
                    ? Results.Created($"/api/users/{userId}/monitors/{result.Value.Id}",
                        MonitorResponse.From(result.Value))
                    : result.Error.ToHttpError();
            });

        monitors.MapPut("/{monitorId:guid}",
            async (Guid userId, Guid monitorId, MonitorRequest request, SiteMonitorService service,
                CancellationToken ct) =>
            {
                var settings = request.ToSettings();
                if (settings.IsFailure)
                    return settings.Error.ToHttpError();

                return (await service.ChangeAsync(userId, monitorId, settings.Value, ct)).ToHttp();
            });

        monitors.MapPost("/{monitorId:guid}/pause",
            async (Guid userId, Guid monitorId, SiteMonitorService service, CancellationToken ct) =>
                (await service.PauseMonitorAsync(userId, monitorId, ct)).ToHttp());

        monitors.MapPost("/{monitorId:guid}/resume",
            async (Guid userId, Guid monitorId, SiteMonitorService service, CancellationToken ct) =>
                (await service.ResumeMonitorAsync(userId, monitorId, ct)).ToHttp());

        monitors.MapDelete("/{monitorId:guid}",
            async (Guid userId, Guid monitorId, SiteMonitorService service, CancellationToken ct) =>
                (await service.DeleteAsync(userId, monitorId, ct)).ToHttp());

        monitors.MapPost("/{monitorId:guid}/check",
            async (Guid userId, Guid monitorId, IMonitorCheckService service, CancellationToken ct) =>
                (await service.CheckOneMonitorAsync(userId, monitorId, ct)).ToHttp(CheckResultResponse.From));

        monitors.MapGet("/{monitorId:guid}/report",
            async (Guid userId, Guid monitorId, DateTimeOffset from, DateTimeOffset to,
                    MonitorReportService service, CancellationToken ct) =>
                (await service.GetAsync(userId, monitorId, from, to, ct)).ToHttp(report => report));
    }
}
