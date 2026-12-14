
using System.Text.Json;

namespace VerityDQ.Core.DataQuality;

public sealed class DataQualityEvaluationRequest
{
    public string DataType { get; set; } = string.Empty;

    public IReadOnlyList<JsonElement> Records { get; set; }
        = Array.Empty<JsonElement>();

    public IReadOnlyList<JsonElement> ReferenceRecords { get; set; }
        = Array.Empty<JsonElement>();

    public IReadOnlyDictionary<string, IReadOnlyList<JsonElement>>
        ReferenceChildRecords
    { get; set; } =
            new Dictionary<string, IReadOnlyList<JsonElement>>(
                StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, IReadOnlyList<JsonElement>>
        ChildRecords
    { get; set; } =
            new Dictionary<string, IReadOnlyList<JsonElement>>(
                StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<DataQualityRule> Rules { get; set; }
        = Array.Empty<DataQualityRule>();
}
