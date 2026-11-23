using Npgsql;

namespace Carpoolio.Api.Repositories;

public sealed record AdminUser(Guid Id, string Username, DateTime CreatedAt, long EventCount, long CarCount);
public sealed record AdminEvent(Guid Id, string Name, DateOnly Date, string? Destination, string ShareCode,
    string CreatorName, DateTime CreatedAt, long CarCount, long PassengerCount);
public sealed record AdminOverview(long TotalUsers, long TotalEvents, long TotalCars, long TotalPassengers,
    IReadOnlyList<AdminUser> Users, IReadOnlyList<AdminEvent> Events);

public sealed class AdminRepository(NpgsqlDataSource dataSource)
{
    public async Task<AdminOverview> GetOverview(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM users), (SELECT count(*) FROM events),
                (SELECT count(*) FROM cars), (SELECT count(*) FROM car_members);
            SELECT u.id, u.username, u.created_at,
                (SELECT count(*) FROM events WHERE created_by_user_id = u.id),
                (SELECT count(*) FROM cars WHERE driver_user_id = u.id)
            FROM users u ORDER BY u.created_at DESC, u.id LIMIT 100;
            SELECT e.id, e.name, e.date, e.destination, e.share_code, u.username, e.created_at,
                (SELECT count(*) FROM cars WHERE event_id = e.id),
                (SELECT count(*) FROM car_members WHERE event_id = e.id)
            FROM events e JOIN users u ON u.id = e.created_by_user_id
            ORDER BY e.created_at DESC, e.id LIMIT 100;
            """, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        var totalUsers = reader.GetInt64(0);
        var totalEvents = reader.GetInt64(1);
        var totalCars = reader.GetInt64(2);
        var totalPassengers = reader.GetInt64(3);
        var users = new List<AdminUser>();
        await reader.NextResultAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            users.Add(new AdminUser(reader.GetGuid(0), reader.GetString(1), reader.GetDateTime(2), reader.GetInt64(3), reader.GetInt64(4)));
        var events = new List<AdminEvent>();
        await reader.NextResultAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            events.Add(new AdminEvent(reader.GetGuid(0), reader.GetString(1), reader.GetFieldValue<DateOnly>(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetDateTime(6),
                reader.GetInt64(7), reader.GetInt64(8)));
        return new AdminOverview(totalUsers, totalEvents, totalCars, totalPassengers, users, events);
    }
}
