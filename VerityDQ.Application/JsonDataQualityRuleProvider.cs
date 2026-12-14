
using System.Text.Json;
using VerityDQ.Application.Abstractions;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application
{
    public sealed class JsonDataQualityRuleProvider : IDataQualityRuleProvider
    {
        private readonly string _filePath;

        private static readonly SemaphoreSlim SaveLock = new(1, 1);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        public JsonDataQualityRuleProvider(string filePath)
        {
            _filePath = filePath;
        }

        public async Task<IReadOnlyList<DataQualityRule>> GetRulesAsync(
            string dataType,
            CancellationToken cancellationToken = default)
        {
            if (!File.Exists(_filePath))
                throw new FileNotFoundException(
                    "Data quality rules file was not found.", _filePath);

            await using var stream = File.OpenRead(_filePath);

            var rules = await JsonSerializer.DeserializeAsync<List<DataQualityRule>>(
                stream, JsonOptions, cancellationToken);

            return rules?
                .Where(r => string.Equals(
                    r.DataType, dataType, StringComparison.OrdinalIgnoreCase))
                .ToList() ?? [];
        }

        // Replaces all saved rules for the data type represented by the supplied rules.
        public async Task SaveRulesAsync(
            IReadOnlyList<DataQualityRule> rules,
            CancellationToken cancellationToken = default)
        {
            if (rules is null || rules.Count == 0)
                throw new ArgumentException(
                    "At least one rule is required.", nameof(rules));

            var dataType = rules[0].DataType;

            if (string.IsNullOrWhiteSpace(dataType) ||
                rules.Any(r => !string.Equals(
                    r.DataType, dataType, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "All rules must belong to the same data type.");
            }

            await SaveLock.WaitAsync(cancellationToken);

            string? tempPath = null;

            try
            {
                var allRules = new List<DataQualityRule>();

                if (File.Exists(_filePath))
                {
                    await using var readStream = File.OpenRead(_filePath);

                    allRules =
                        await JsonSerializer.DeserializeAsync<List<DataQualityRule>>(
                            readStream, JsonOptions, cancellationToken) ?? [];
                }

                // Preserve the highest ID, including IDs belonging to rules being replaced.
                var nextId = allRules.Count > 0
                    ? allRules.Max(r => r.Id) + 1
                    : 1;

                // Remove the previously saved rules for this data type.
                allRules.RemoveAll(r => string.Equals(
                    r.DataType, dataType, StringComparison.OrdinalIgnoreCase));

                // Activate proposals and assign new permanent IDs.
                foreach (var rule in rules)
                {
                    rule.Id = nextId++;
                    rule.Active = "Y";
                    allRules.Add(rule);
                }

                var fullPath = Path.GetFullPath(_filePath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

                tempPath = fullPath + ".tmp";

                await using (var writeStream = File.Create(tempPath))
                {
                    await JsonSerializer.SerializeAsync(
                        writeStream, allRules, JsonOptions, cancellationToken);
                }

                File.Move(tempPath, fullPath, true);
            }
            finally
            {
                if (tempPath is not null && File.Exists(tempPath))
                    File.Delete(tempPath);

                SaveLock.Release();
            }
        }
    }
}
