

using Dapper;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using VerityDQ.Application.Abstractions;

namespace VerityDQ.Application.Data
{
    public sealed class SqlServerPPDMDataProvider : IPPDMDataProvider
    {
        private const int UwiBatchSize = 1000;

        private const string SqlMarkerPickByUwi = """
                SELECT 
                   STRAT_NAME_SET_ID,
                   STRAT_UNIT_ID,
                   UWI,
                   INTERP_ID,
                   DOMINANT_LITHOLOGY,
                   PICK_DEPTH,
                   REMARK
                FROM dbo.STRAT_WELL_SECTION
                WHERE UWI IN @Uwis;
                """;

        private const string SqlMarkerPick = """
           SELECT
              STRAT_NAME_SET_ID,
              STRAT_UNIT_ID,
              UWI,
              INTERP_ID,
              DOMINANT_LITHOLOGY,
              PICK_DEPTH,
              REMARK
           FROM dbo.STRAT_WELL_SECTION;
           """;

        private const string Sql = """
            SELECT
                UWI,
                COMPLETION_DATE,
                FINAL_TD,
                WELL_NAME,
                SURFACE_LATITUDE,
                SURFACE_LONGITUDE,
                LEASE_NAME,
                DEPTH_DATUM_ELEV,
                DEPTH_DATUM,
                OPERATOR,
                ASSIGNED_FIELD,
                CURRENT_STATUS,
                GROUND_ELEV,
                REMARK,
                SPUD_DATE
            FROM dbo.WELL;
            """;

        private const string SqlByUwi = """
            SELECT
                UWI,
                COMPLETION_DATE,
                FINAL_TD,
                WELL_NAME,
                SURFACE_LATITUDE,
                SURFACE_LONGITUDE,
                LEASE_NAME,
                DEPTH_DATUM_ELEV,
                DEPTH_DATUM,
                OPERATOR,
                ASSIGNED_FIELD,
                CURRENT_STATUS,
                GROUND_ELEV,
                REMARK,
                SPUD_DATE
            FROM dbo.WELL
            WHERE UWI IN @Uwis;
            """;

        public async Task<IReadOnlyList<JsonElement>> GetWellBoresAsync(
            string connectionString,
            CancellationToken cancellationToken = default)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            var command = new CommandDefinition(
                Sql,
                cancellationToken: cancellationToken);

            var rows = await connection.QueryAsync(command);

            return ConvertToJsonElements(rows);
        }

        public async Task<IReadOnlyList<JsonElement>> GetWellBoresByUwiAsync(
            string connectionString,
            IReadOnlyCollection<string> uwis,
            CancellationToken cancellationToken = default)
        {
            var uniqueUwis = uwis
                .Where(uwi => !string.IsNullOrWhiteSpace(uwi))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (uniqueUwis.Count == 0)
                return Array.Empty<JsonElement>();

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            var records = new List<JsonElement>();

            for (var i = 0; i < uniqueUwis.Count; i += UwiBatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var batch = uniqueUwis
                    .Skip(i)
                    .Take(UwiBatchSize)
                    .ToArray();

                var command = new CommandDefinition(
                    SqlByUwi,
                    new { Uwis = batch },
                    cancellationToken: cancellationToken);

                var rows = await connection.QueryAsync(command);

                records.AddRange(ConvertToJsonElements(rows));
            }

            return records;
        }

        private static List<JsonElement> ConvertToJsonElements(
            IEnumerable<dynamic> rows)
        {
            var records = new List<JsonElement>();

            foreach (IDictionary<string, object> row in rows)
            {
                records.Add(JsonSerializer.SerializeToElement(row));
            }

            return records;
        }

        public async Task<IReadOnlyList<JsonElement>> GetRecordsAsync(string connectionString, string dataType,
            CancellationToken cancellationToken = default)
        {
            var sql = dataType switch
            {
                "MarkerPick" => SqlMarkerPick,
                _ => throw new ArgumentException(
                    $"Unsupported PPDM data type: {dataType}",
                    nameof(dataType))
            };

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            var command = new CommandDefinition(
                sql,
                cancellationToken: cancellationToken);

            var rows = await connection.QueryAsync(command);

            return ConvertToJsonElements(rows);
        }

        public async Task<IReadOnlyList<JsonElement>> GetRecordsByUwiAsync(
           string connectionString,
           string dataType,
           IReadOnlyCollection<string> uwis,
           CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(uwis);

            var sql = dataType.Trim().ToUpperInvariant() switch
            {
                "WELLBORE" => SqlByUwi,
                "MARKERPICK" => SqlMarkerPickByUwi,
                _ => throw new ArgumentException(
                    $"Unsupported PPDM data type: {dataType}",
                    nameof(dataType))
            };

            var uniqueUwis = uwis
                .Where(uwi => !string.IsNullOrWhiteSpace(uwi))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (uniqueUwis.Count == 0)
                return Array.Empty<JsonElement>();

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            var records = new List<JsonElement>();

            for (var i = 0; i < uniqueUwis.Count; i += UwiBatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var batch = uniqueUwis
                    .Skip(i)
                    .Take(UwiBatchSize)
                    .ToArray();

                var command = new CommandDefinition(
                    sql,
                    new { Uwis = batch },
                    cancellationToken: cancellationToken);

                var rows = await connection.QueryAsync(command);

                records.AddRange(ConvertToJsonElements(rows));
            }

            return records;
        }
    }
}

