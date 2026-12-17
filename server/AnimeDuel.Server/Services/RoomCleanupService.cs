namespace AnimeDuel.Server.Services;

/// <summary>Periodically removes expired rooms and their credentials, even when idle.</summary>
public sealed class RoomCleanupService(RoomService rooms, TimeProvider? timeProvider = null) : BackgroundService
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), _timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            rooms.CleanupExpired();
    }
}
