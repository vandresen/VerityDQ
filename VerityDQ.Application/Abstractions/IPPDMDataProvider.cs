using System.Text.Json;

namespace VerityDQ.Application.Abstractions
{
    public interface IPPDMDataProvider
    {
        Task<IReadOnlyList<JsonElement>> GetWellBoresAsync(
            string connectionString,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<JsonElement>> GetWellBoresByUwiAsync(
            string connectionString,
            IReadOnlyCollection<string> uwis,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<JsonElement>> GetRecordsAsync(
            string connectionString,
            string dataType,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<JsonElement>> GetRecordsByUwiAsync(
            string connectionString,
            string dataType,
            IReadOnlyCollection<string> uwis,
            CancellationToken cancellationToken = default);
    }
}