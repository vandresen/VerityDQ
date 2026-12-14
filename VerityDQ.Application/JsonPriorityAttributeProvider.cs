using System.Text.Json;
using VerityDQ.Application.Abstractions;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application;

public sealed class JsonPriorityAttributeProvider : IPriorityAttributeProvider
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private IReadOnlyList<PriorityAttributeDefinition>? _priorityAttributes;

    public JsonPriorityAttributeProvider(string filePath)
    {
        _filePath = filePath;
    }

    public async Task<IReadOnlyList<PriorityAttributeDefinition>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (_priorityAttributes is not null)
            return _priorityAttributes;

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (_priorityAttributes is not null)
                return _priorityAttributes;

            if (!File.Exists(_filePath))
                throw new FileNotFoundException("Priority attribute catalog was not found.", _filePath);

            await using var stream = File.OpenRead(_filePath);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            _priorityAttributes = await JsonSerializer.DeserializeAsync<List<PriorityAttributeDefinition>>(stream, options, cancellationToken) ?? [];

            return _priorityAttributes;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IReadOnlyList<PriorityAttributeDefinition>> GetByDataTypeAsync(string dataType, CancellationToken cancellationToken = default)
    {
        var attributes = await GetAllAsync(cancellationToken);

        return attributes.Where(attribute => string.Equals(attribute.DataType, dataType, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}