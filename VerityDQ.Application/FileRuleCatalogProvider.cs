using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using VerityDQ.Application.Abstractions;

namespace VerityDQ.Application
{
    public sealed class FileRuleCatalogProvider : IRuleCatalogProvider
    {
        private static readonly string CatalogPath = Path.Combine(
            AppContext.BaseDirectory, "Data", "Catalogs", "RuleCatalog", "RuleCatalogJson.json");

        private string? _cached;

        public async Task<string> GetCatalogJsonAsync(CancellationToken cancellationToken = default)
        {
            if (_cached is not null) return _cached;

            var raw = await File.ReadAllTextAsync(CatalogPath, cancellationToken);

            // Re-serialize without indentation to save tokens, and fail early if the JSON is invalid.
            using var doc = JsonDocument.Parse(raw);
            _cached = JsonSerializer.Serialize(doc.RootElement);
            return _cached;
        }
    }
}
