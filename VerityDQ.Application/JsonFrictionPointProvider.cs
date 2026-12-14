using System.Text.Json;
using System.Text.Json.Serialization;
using VerityDQ.Application.Abstractions;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application;

public sealed class JsonFrictionPointProvider : IFrictionPointProvider
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private IReadOnlyList<FrictionPointDefinition>? _frictionPoints;

    public JsonFrictionPointProvider(string filePath)
    {
        _filePath = filePath;
    }

    public async Task<IReadOnlyList<FrictionPointDefinition>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (_frictionPoints is not null)
            return _frictionPoints;

        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (_frictionPoints is not null)
                return _frictionPoints;

            if (!File.Exists(_filePath))
                throw new FileNotFoundException("Friction point catalog was not found.", _filePath);

            await using var stream = File.OpenRead(_filePath);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            options.Converters.Add(new JsonStringEnumConverter());

            _frictionPoints = await JsonSerializer.DeserializeAsync<List<FrictionPointDefinition>>(stream, options, cancellationToken) ?? [];

            return _frictionPoints;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<IReadOnlyList<FrictionPointDefinition>> GetByDataTypeAsync(string dataType, CancellationToken cancellationToken = default)
    {
        var frictionPoints = await GetAllAsync(cancellationToken);

        return frictionPoints
            .Where(point => string.Equals(point.DataType, dataType, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
