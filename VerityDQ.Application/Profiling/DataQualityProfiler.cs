using System.Globalization;
using System.Text.Json;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Profiling
{
    public sealed class DataQualityProfiler
    {

        public DataQualityProfile Profile(string dataType, IReadOnlyList<JsonElement> records, IReadOnlyList<string> attributes)
        {
            var profile = new DataQualityProfile { DataType = dataType, RecordCount = records.Count };

            foreach (var attribute in attributes)
            {
                var values = records.Select(record => record.ValueKind == JsonValueKind.Object && record.TryGetProperty(attribute, out var value) ? value : (JsonElement?)null).ToList();
                var presentValues = values.Where(v => v.HasValue && v.Value.ValueKind != JsonValueKind.Null && v.Value.ValueKind != JsonValueKind.Undefined).Select(v => v!.Value).ToList();
                var emptyValues = presentValues.Where(v => v.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(v.GetString())).ToList();
                var nonEmptyValues = presentValues.Where(v => !(v.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(v.GetString())) && !IsSentinelValue(v)).ToList();

                var numericValues = nonEmptyValues.Select(v => decimal.TryParse(v.ValueKind == JsonValueKind.Number ? v.GetRawText() : v.ValueKind == JsonValueKind.String ? v.GetString() : null, NumberStyles.Any, CultureInfo.InvariantCulture, out var number) ? (decimal?)number : null).Where(v => v.HasValue).Select(v => v!.Value).ToList();
                var dateValues = nonEmptyValues.Select(v => DateTime.TryParse(v.ValueKind == JsonValueKind.String ? v.GetString() : null, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? (DateTime?)date : null).Where(v => v.HasValue).Select(v => v!.Value).ToList();

                profile.Attributes.Add(new DataAttributeProfile
                {
                    AttributeName = attribute,
                    ObservedDataType = presentValues.Count == 0 ? "Unknown" : string.Join(", ", presentValues.Select(v => v.ValueKind.ToString()).Distinct()),
                    MissingCount = values.Count(v => !v.HasValue),
                    NullCount = values.Count(v => v.HasValue && v.Value.ValueKind == JsonValueKind.Null),
                    EmptyCount = emptyValues.Count,
                    SentinelCount = presentValues.Count(IsSentinelValue),
                    DistinctCount = nonEmptyValues.Select(v => v.GetRawText()).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                    MinimumNumericValue = numericValues.Count > 0 ? numericValues.Min() : null,
                    MaximumNumericValue = numericValues.Count > 0 ? numericValues.Max() : null,
                    MinimumDateValue = dateValues.Count > 0 ? dateValues.Min() : null,
                    MaximumDateValue = dateValues.Count > 0 ? dateValues.Max() : null
                });
            }

            return profile;
        }

        private static bool IsSentinelValue(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Number && decimal.TryParse(value.GetRawText(), NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
                return MissingValueDefinitions.NumericValues.Contains(number);

            if (value.ValueKind != JsonValueKind.String)
                return false;

            var text = value.GetString()?.Trim();

            if (string.IsNullOrEmpty(text))
                return false;

            if (MissingValueDefinitions.TextValues.Contains(text))
                return true;

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out number) && MissingValueDefinitions.NumericValues.Contains(number))
                return true;

            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && MissingValueDefinitions.DateValues.Contains(date.Date);
        }


        private static string NormalizeValue(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Number && decimal.TryParse(value.GetRawText(), NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
                return number.ToString(CultureInfo.InvariantCulture);

            if (value.ValueKind == JsonValueKind.String)
                return value.GetString()?.Trim() ?? string.Empty;

            return value.GetRawText();
        }
    }
}
