using Npgsql;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class PostgresIntegrationTests
{
    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
        ?? "Host=localhost;Port=5432;Database=abshir_yemen;Username=abshir_app;Password=development-only";

    [Fact]
    public async Task Appointment_slot_migration_and_foreign_key_are_applied()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var migrationCommand = new NpgsqlCommand(
            """SELECT COUNT(*) FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261229224517_SchemaUpdate20261229224514'""",
            connection);
        Assert.Equal(1L, (long)(await migrationCommand.ExecuteScalarAsync())!);

        await using var foreignKeyCommand = new NpgsqlCommand(
            """SELECT COUNT(*) FROM pg_constraint WHERE conname = 'FK_Appointments_AppointmentSlots_AppointmentSlotId' AND contype = 'f'""",
            connection);
        Assert.Equal(1L, (long)(await foreignKeyCommand.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task PostgreSql_check_constraint_rejects_non_positive_slot_capacity()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "AppointmentSlots"
                ("Id", "LocationName", "StartsAt", "EndsAt", "Capacity", "ReservedCount", "IsOpen")
            VALUES
                (@id, @location, @startsAt, @endsAt, 0, 0, TRUE)
            """,
            connection);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("location", $"invalid-capacity-{Guid.NewGuid():N}");
        command.Parameters.AddWithValue("startsAt", DateTimeOffset.UtcNow.AddDays(2));
        command.Parameters.AddWithValue("endsAt", DateTimeOffset.UtcNow.AddDays(2).AddHours(1));

        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task Concurrent_reservations_never_exceed_slot_capacity()
    {
        var slotId = Guid.NewGuid();
        var location = $"concurrency-test-{slotId:N}";
        var startsAt = DateTimeOffset.UtcNow.AddDays(3);

        await using (var setup = new NpgsqlConnection(ConnectionString))
        {
            await setup.OpenAsync();
            await using var insert = new NpgsqlCommand(
                """
                INSERT INTO "AppointmentSlots"
                    ("Id", "LocationName", "StartsAt", "EndsAt", "Capacity", "ReservedCount", "IsOpen")
                VALUES (@id, @location, @startsAt, @endsAt, 3, 0, TRUE)
                """,
                setup);
            insert.Parameters.AddWithValue("id", slotId);
            insert.Parameters.AddWithValue("location", location);
            insert.Parameters.AddWithValue("startsAt", startsAt);
            insert.Parameters.AddWithValue("endsAt", startsAt.AddHours(1));
            await insert.ExecuteNonQueryAsync();
        }

        try
        {
            var attempts = Enumerable.Range(0, 12).Select(async _ =>
            {
                await using var connection = new NpgsqlConnection(ConnectionString);
                await connection.OpenAsync();
                await using var reserve = new NpgsqlCommand(
                    """
                    UPDATE "AppointmentSlots"
                    SET "ReservedCount" = "ReservedCount" + 1
                    WHERE "Id" = @id AND "IsOpen" = TRUE AND "ReservedCount" < "Capacity"
                    RETURNING "ReservedCount"
                    """,
                    connection);
                reserve.Parameters.AddWithValue("id", slotId);
                return await reserve.ExecuteScalarAsync() is not null;
            });

            var outcomes = await Task.WhenAll(attempts);
            Assert.Equal(3, outcomes.Count(reserved => reserved));

            await using var verify = new NpgsqlConnection(ConnectionString);
            await verify.OpenAsync();
            await using var query = new NpgsqlCommand(
                """SELECT "ReservedCount" FROM "AppointmentSlots" WHERE "Id" = @id""",
                verify);
            query.Parameters.AddWithValue("id", slotId);
            Assert.Equal(3, (int)(await query.ExecuteScalarAsync())!);
        }
        finally
        {
            await using var cleanup = new NpgsqlConnection(ConnectionString);
            await cleanup.OpenAsync();
            await using var delete = new NpgsqlCommand(
                """DELETE FROM "AppointmentSlots" WHERE "Id" = @id""",
                cleanup);
            delete.Parameters.AddWithValue("id", slotId);
            await delete.ExecuteNonQueryAsync();
        }
    }
}
