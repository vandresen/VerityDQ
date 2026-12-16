
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;
using VerityDQ.Application.Abstractions;
using VerityDQ.Application.Extensions;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application;

public sealed class DataQualityEngine : IDataQualityEngine
{
    private static readonly IReadOnlyDictionary<string, DataQualityDimension>
        SupportedFunctions =
            new Dictionary<string, DataQualityDimension>(
                StringComparer.OrdinalIgnoreCase)
            {
                ["Completeness"] = DataQualityDimension.Completeness,
                ["Uniqueness"] = DataQualityDimension.Uniqueness,
                ["ValidityRange"] = DataQualityDimension.Validity,
                ["Consistency"] = DataQualityDimension.Consistency,
                ["Entirety"] = DataQualityDimension.Entirety
            };

    public Task<DataQualityReport> EvaluateAsync(
        DataQualityEvaluationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var findings = new List<DataQualityFinding>();
        var ruleErrors = new List<DataQualityRuleError>();

        var rules = request.Rules
            .Where(rule =>
                string.Equals(
                    rule.Active, "Y",
                    StringComparison.OrdinalIgnoreCase))
            .Where(rule =>
                string.Equals(
                    rule.DataType, request.DataType,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var rule in rules)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!TryGetDimension(
                rule.RuleFunction,
                out var expectedDimension))
            {
                ruleErrors.Add(new DataQualityRuleError(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    RuleFunction: rule.RuleFunction ?? string.Empty,
                    Message: $"Unsupported rule function '{rule.RuleFunction}'."));

                continue;
            }

            if (!ValidateRuleType(rule, expectedDimension, ruleErrors))
                continue;

            // TryGetDimension above rejects null/unsupported functions.
            switch (rule.RuleFunction!.Trim().ToUpperInvariant())
            {
                case "COMPLETENESS":
                    EvaluateCompleteness(
                        request, rule, findings, ruleErrors, cancellationToken);
                    break;

                case "UNIQUENESS":
                    EvaluateUniqueness(
                        request, rule, findings, ruleErrors, cancellationToken);
                    break;

                case "VALIDITYRANGE":
                    EvaluateValidityRange(
                        request, rule, findings, ruleErrors, cancellationToken);
                    break;
                case "CONSISTENCY":
                    EvaluateConsistency(
                        request, rule, findings, ruleErrors, cancellationToken);
                    break;
                case "ENTIRETY":
                    EvaluateEntirety(
                        request, rule, findings, ruleErrors, cancellationToken);
                    break;
            }
        }

        int recordsEvaluated = request.Records.Count;

        int recordsWithIssues = findings
            .Where(f => f.RecordIndex.HasValue)
            .Select(f => f.RecordIndex!.Value)
            .Distinct()
            .Count();

        var report = new DataQualityReport(
            Source: request.DataType,
            GeneratedAt: DateTimeOffset.UtcNow,
            Findings: findings,
            RuleErrors: ruleErrors)
        {
            RecordsEvaluated = recordsEvaluated,
            RecordsWithIssues = recordsWithIssues,
            RecordsPassed = recordsEvaluated - recordsWithIssues,
            TotalFindings = findings.Count,

            DimensionStatistics = BuildDimensionStatistics(rules, findings, ruleErrors),
            RuleStatistics = BuildRuleStatistics(rules, findings)
        };

        return Task.FromResult(report);
    }

    private static bool TryGetDimension(
        string? ruleFunction,
        out DataQualityDimension dimension)
    {
        dimension = default;

        return !string.IsNullOrWhiteSpace(ruleFunction) &&
               SupportedFunctions.TryGetValue(
                   ruleFunction.Trim(), out dimension);
    }

    private static IReadOnlyList<DataQualityDimensionStatistic>
    BuildDimensionStatistics(
        IReadOnlyList<DataQualityRule> rules,
        IReadOnlyList<DataQualityFinding> findings,
        IReadOnlyList<DataQualityRuleError> ruleErrors)
    {
        return Enum.GetValues<DataQualityDimension>()
            .Select(dimension =>
            {
                var dimensionRules = rules
                    .Where(rule =>
                        Enum.TryParse<DataQualityDimension>(
                            rule.RuleType,
                            true,
                            out var ruleDimension)
                        && ruleDimension == dimension)
                    .ToList();

                var dimensionFindings = findings
                    .Where(f => f.Dimension == dimension)
                    .ToList();

                int recordsAffected = dimensionFindings
                    .Where(f => f.RecordIndex.HasValue)
                    .Select(f => f.RecordIndex!.Value)
                    .Distinct()
                    .Count();

                int rulesExecuted = dimensionRules
                    .Count(rule =>
                        !ruleErrors.Any(error => error.RuleId == rule.Id));

                return new DataQualityDimensionStatistic(
                    Dimension: dimension,
                    RecordsAffected: recordsAffected,
                    TotalFindings: dimensionFindings.Count)
                {
                    RulesConfigured = dimensionRules.Count,
                    RulesExecuted = rulesExecuted
                };
            })
            .ToList();
    }

    private static IReadOnlyList<DataQualityRuleStatistic>
        BuildRuleStatistics(
        IReadOnlyList<DataQualityRule> rules,
        IReadOnlyList<DataQualityFinding> findings)
    {
        return rules
            .Select(rule =>
            {
                string ruleId = rule.Id.ToString(
                    CultureInfo.InvariantCulture);

                var ruleFindings = findings
                    .Where(f => f.RuleId == ruleId)
                    .ToList();

                DataQualityDimension? dimension = null;

                if (TryGetDimension(
                    rule.RuleFunction, out var expectedDimension))
                {
                    dimension = expectedDimension;
                }
                else if (Enum.TryParse<DataQualityDimension>(
                    rule.RuleType,
                    true,
                    out var parsedDimension))
                {
                    dimension = parsedDimension;
                }

                int recordsAffected = ruleFindings
                    .Where(f => f.RecordIndex.HasValue)
                    .Select(f => f.RecordIndex!.Value)
                    .Distinct()
                    .Count();

                return new DataQualityRuleStatistic(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    Dimension: dimension,
                    RecordsAffected: recordsAffected,
                    TotalFindings: ruleFindings.Count);
            })
            .OrderByDescending(r => r.TotalFindings)
            .ThenBy(r => r.RuleName)
            .ToList();
    }

    private static bool ValidateRuleType(
        DataQualityRule rule,
        DataQualityDimension expectedDimension,
        List<DataQualityRuleError> ruleErrors)
    {
        if (string.IsNullOrWhiteSpace(rule.RuleType))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "RuleType is required."));

            return false;
        }

        if (!Enum.TryParse<DataQualityDimension>(
            rule.RuleType.Trim(),
            ignoreCase: true,
            out var actualDimension))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: $"Unsupported RuleType '{rule.RuleType}'."));

            return false;
        }

        if (actualDimension != expectedDimension)
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message:
                    $"RuleType '{rule.RuleType}' does not match " +
                    $"RuleFunction '{rule.RuleFunction}'. " +
                    $"Expected RuleType '{expectedDimension}'."));

            return false;
        }

        return true;
    }

    private static void EvaluateCompleteness(
        DataQualityEvaluationRequest request,
        DataQualityRule rule,
        List<DataQualityFinding> findings,
        List<DataQualityRuleError> ruleErrors,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rule.DataAttribute))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "Completeness rule requires a DataAttribute."));

            return;
        }

        for (int i = 0; i < request.Records.Count; i++)
        {
            JsonElement record = request.Records[i];
            cancellationToken.ThrowIfCancellationRequested();

            if (!record.TryGetProperty(
                rule.DataAttribute, out JsonElement value)
                || IsMissingValue(value))
            {
                findings.Add(new DataQualityFinding(
                    RuleId: rule.Id.ToString(CultureInfo.InvariantCulture),
                    Title: rule.RuleName,
                    Description: string.IsNullOrWhiteSpace(
                        rule.RuleDescription)
                        ? $"Missing value for {rule.DataAttribute}."
                        : rule.RuleDescription,
                    Dimension: DataQualityDimension.Completeness,
                    Severity: "Error",
                    TableName: request.DataType,
                    RecordIndex: i,
                    RecordIdentifier: GetRecordIdentifier(record)));
            }
        }
    }

    private static void EvaluateUniqueness(
        DataQualityEvaluationRequest request,
        DataQualityRule rule,
        List<DataQualityFinding> findings,
        List<DataQualityRuleError> ruleErrors,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rule.RuleParameters))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message:
                    "Uniqueness rule requires RuleParameters containing " +
                    "one or more attribute names."));

            return;
        }

        string[] attributes = rule.RuleParameters.Split(
            ';',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        if (attributes.Length == 0)
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message:
                    "Uniqueness rule requires at least one valid attribute " +
                    "in RuleParameters."));

            return;
        }

        // Map each generated key to the records that share that key.
        var recordsByKey =
            new Dictionary<string, List<(JsonElement Record, int Index)>>(
                StringComparer.Ordinal);

        for (int i = 0; i < request.Records.Count; i++)
        {
            JsonElement record = request.Records[i];
            cancellationToken.ThrowIfCancellationRequested();

            string? key = BuildUniquenessKey(
                record, rule.RuleParameters);

            // Incomplete keys are left for Completeness rules to detect.
            if (key is null)
                continue;

            string hash = key.GetSHA256Hash();

            if (!recordsByKey.TryGetValue(hash, out var matchingRecords))
            {
                matchingRecords = [];
                recordsByKey.Add(hash, matchingRecords);
            }

            matchingRecords.Add((record, i));
        }

        foreach (var duplicateGroup in recordsByKey.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (duplicateGroup.Count < 2)
                continue;

            foreach (var duplicate in duplicateGroup)
            {
                findings.Add(new DataQualityFinding(
                    RuleId: rule.Id.ToString(CultureInfo.InvariantCulture),
                    Title: rule.RuleName,
                    Description: string.IsNullOrWhiteSpace(rule.RuleDescription)
                        ? $"Duplicate key found for rule '{rule.RuleName}'."
                        : rule.RuleDescription,
                    Dimension: DataQualityDimension.Uniqueness,
                    Severity: "Error",
                    TableName: request.DataType,
                    RecordIdentifier: GetRecordIdentifier(duplicate.Record),
                    RecordIndex: duplicate.Index));
            }
        }
    }


    private static void EvaluateValidityRange(
        DataQualityEvaluationRequest request,
        DataQualityRule rule,
        List<DataQualityFinding> findings,
        List<DataQualityRuleError> ruleErrors,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rule.DataAttribute))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "ValidityRange rule requires a DataAttribute."));

            return;
        }

        if (!TryParseRange(rule.RuleParameters, out double minRange, out double maxRange))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: $"Invalid range parameters '{rule.RuleParameters}'. Expected MinRange and MaxRange numeric values, with MinRange less than or equal to MaxRange."));

            return;
        }

        for (int i = 0; i < request.Records.Count; i++)
        {
            JsonElement record = request.Records[i];
            cancellationToken.ThrowIfCancellationRequested();

            if (!TryGetPropertyIgnoreCase(record, rule.DataAttribute, out JsonElement value))
            {
                // Missing values are handled by Completeness.
                continue;
            }

            if (IsMissingValue(value))
                continue;

            // A range rule requires a numeric value.
            if (value.ValueKind != JsonValueKind.Number
                || !value.TryGetDouble(out double number)
                || !double.IsFinite(number)
                || number < minRange
                || number > maxRange)
            {
                findings.Add(new DataQualityFinding(
                    RuleId: rule.Id.ToString(CultureInfo.InvariantCulture),
                    Title: rule.RuleName,
                    Description: string.IsNullOrWhiteSpace(rule.RuleDescription)
                        ? $"{rule.DataAttribute} must be between {minRange} and {maxRange}, inclusive."
                        : rule.RuleDescription,
                    Dimension: DataQualityDimension.Validity,
                    Severity: "Error",
                    TableName: request.DataType,
                    RecordIndex: i,
                    RecordIdentifier: GetRecordIdentifier(record)));
            }
        }
    }



    private static void EvaluateConsistency(
        DataQualityEvaluationRequest request,
        DataQualityRule rule,
        List<DataQualityFinding> findings,
        List<DataQualityRuleError> ruleErrors,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rule.DataAttribute))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "Consistency rule requires a DataAttribute."));

            return;
        }

        if (!DataTypeDefinitions.TryGetKeyAttributes(
                request.DataType, out var keyAttributes)
            || keyAttributes.Count == 0)
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message:
                    $"No key definition exists for data type '{request.DataType}'."));

            return;
        }

        if (request.ReferenceRecords.Count == 0)
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "Consistency evaluation requires reference records."));

            return;
        }

        // Build reference lookup using the configured composite key.
        var referenceByKey =
            new Dictionary<string, JsonElement>(StringComparer.Ordinal);

        foreach (JsonElement referenceRecord in request.ReferenceRecords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!TryBuildCompositeKey(
                    referenceRecord, keyAttributes,
                    out string key, out _))
            {
                continue;
            }

            if (!referenceByKey.TryAdd(key, referenceRecord))
            {
                ruleErrors.Add(new DataQualityRuleError(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    RuleFunction: rule.RuleFunction,
                    Message:
                        $"Reference data contains duplicate key for " +
                        $"'{request.DataType}': {key}."));

                return;
            }
        }

        // Numeric comparisons require a tolerance.
        double tolerance = 0;

        if (IsNumericAttribute(request.Records, rule.DataAttribute))
        {
            if (!TryParseTolerance(rule.RuleParameters, out tolerance))
            {
                ruleErrors.Add(new DataQualityRuleError(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    RuleFunction: rule.RuleFunction,
                    Message:
                        $"Invalid tolerance parameters '{rule.RuleParameters}'."));

                return;
            }
        }

        for (int i = 0; i < request.Records.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            JsonElement record = request.Records[i];

            if (!TryBuildCompositeKey(
                    record, keyAttributes,
                    out string key, out string missingAttribute))
            {
                AddConsistencyFinding(
                    request, rule, record, i, findings,
                    $"Primary record is missing key attribute '{missingAttribute}'.");

                continue;
            }

            if (!referenceByKey.TryGetValue(
                    key, out JsonElement referenceRecord))
            {
                AddConsistencyFinding(
                    request, rule, record, i, findings,
                    $"No reference record was found for key '{key}'.");

                continue;
            }

            if (!TryGetPropertyIgnoreCase(
                    record, rule.DataAttribute, out JsonElement primaryValue))
            {
                // Primary missing values are handled by Completeness.
                continue;
            }

            if (!TryGetPropertyIgnoreCase(
                    referenceRecord, rule.DataAttribute,
                    out JsonElement referenceValue))
            {
                ruleErrors.Add(new DataQualityRuleError(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    RuleFunction: rule.RuleFunction,
                    Message:
                        $"Reference record for key '{key}' is missing " +
                        $"attribute '{rule.DataAttribute}'."));

                return;
            }

            if (IsMissingValue(primaryValue) || IsMissingValue(referenceValue) || IsConsistencySkipValue(primaryValue) || IsConsistencySkipValue(referenceValue))
                continue;

            if (!ValuesAreConsistent(
                    primaryValue, referenceValue, tolerance))
            {
                AddConsistencyFinding(
                    request, rule, record, i, findings,
                    $"{rule.DataAttribute} differs from the reference value.");
            }
        }
    }



    private static void EvaluateEntirety(
        DataQualityEvaluationRequest request,
        DataQualityRule rule,
        List<DataQualityFinding> findings,
        List<DataQualityRuleError> ruleErrors,
        CancellationToken cancellationToken)
    {
        // DataAttribute is intentionally ignored.

        if (string.IsNullOrWhiteSpace(rule.RuleParameters))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "Entirety rule requires RuleParameters."));

            return;
        }

        string childDataType;
        string requiredAttribute;
        string requiredValue;

        // Read the required object definition from RuleParameters.
        try
        {
            using JsonDocument document =
                JsonDocument.Parse(rule.RuleParameters);

            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !TryGetPropertyIgnoreCase(
                    root, "DataType", out JsonElement typeValue)
                || typeValue.ValueKind != JsonValueKind.String)
            {
                ruleErrors.Add(new DataQualityRuleError(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    RuleFunction: rule.RuleFunction,
                    Message: "Entirety RuleParameters must contain a string DataType property."));

                return;
            }

            childDataType = typeValue.GetString() ?? string.Empty;

            // Find the single property identifying the required object.
            var objectProperties = root.EnumerateObject()
                .Where(p => !p.Name.Equals(
                    "DataType", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (objectProperties.Count != 1
                || objectProperties[0].Value.ValueKind != JsonValueKind.String)
            {
                ruleErrors.Add(new DataQualityRuleError(
                    RuleId: rule.Id,
                    RuleName: rule.RuleName,
                    RuleFunction: rule.RuleFunction,
                    Message:
                        "Entirety RuleParameters must contain exactly one " +
                        "required-object attribute with a string value, " +
                        "in addition to DataType."));

                return;
            }

            requiredAttribute = objectProperties[0].Name;
            requiredValue = objectProperties[0].Value.GetString() ?? string.Empty;
        }
        catch (JsonException)
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message: "Entirety RuleParameters contains invalid JSON."));

            return;
        }

        if (string.IsNullOrWhiteSpace(childDataType)
            || string.IsNullOrWhiteSpace(requiredAttribute)
            || string.IsNullOrWhiteSpace(requiredValue))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message:
                    "Entirety DataType, required attribute, and required value " +
                    "cannot be empty."));

            return;
        }

        // Retrieve the related records for the specified DataType.
        if (!request.ChildRecords.TryGetValue(childDataType, out var childRecords))
        {
            ruleErrors.Add(new DataQualityRuleError(
                RuleId: rule.Id,
                RuleName: rule.RuleName,
                RuleFunction: rule.RuleFunction,
                Message:
                    $"Entirety evaluation requires child records " +
                    $"for DataType '{childDataType}'."));

            return;
        }

        // Build a lookup:
        // UWI -> required objects found for that UWI.
        var existingObjects =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (JsonElement childRecord in childRecords)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!TryGetPropertyIgnoreCase(
                    childRecord, "UWI", out JsonElement uwiValue)
                || IsMissingValue(uwiValue)
                || !TryGetPropertyIgnoreCase(
                    childRecord, requiredAttribute, out JsonElement objectValue)
                || IsMissingValue(objectValue))
            {
                continue;
            }

            string uwi = GetValueAsString(uwiValue);
            string objectName = GetValueAsString(objectValue);

            if (!existingObjects.TryGetValue(uwi, out var objects))
            {
                objects = new HashSet<string>(StringComparer.Ordinal);
                existingObjects.Add(uwi, objects);
            }

            objects.Add(objectName);
        }

        // Evaluate each primary record.
        for (int i = 0; i < request.Records.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            JsonElement record = request.Records[i];

            string? uwi = null;

            if (TryGetPropertyIgnoreCase(
                    record, "UWI", out JsonElement primaryUwi)
                && !IsMissingValue(primaryUwi))
            {
                uwi = GetValueAsString(primaryUwi);
            }

            bool exists =
                uwi is not null
                && existingObjects.TryGetValue(uwi, out var objects)
                && objects.Contains(requiredValue);

            if (!exists)
            {
                findings.Add(new DataQualityFinding(
                    RuleId: rule.Id.ToString(CultureInfo.InvariantCulture),
                    Title: rule.RuleName,
                    Description:
                        $"Missing required {childDataType} " +
                        $"where {requiredAttribute} = '{requiredValue}'.",
                    Dimension: DataQualityDimension.Entirety,
                    Severity: "Error",
                    TableName: request.DataType,
                    RecordIndex: i,
                    RecordIdentifier: uwi));
            }
        }
    }


    private static bool TryParseRange(string? parameters, out double minRange, out double maxRange)
    {
        minRange = 0;
        maxRange = 0;

        if (string.IsNullOrWhiteSpace(parameters))
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(parameters);

            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !TryGetPropertyIgnoreCase(
                    root, "MinRange", out JsonElement minValue)
                || !TryGetPropertyIgnoreCase(
                    root, "MaxRange", out JsonElement maxValue)
                || minValue.ValueKind != JsonValueKind.Number
                || maxValue.ValueKind != JsonValueKind.Number
                || !minValue.TryGetDouble(out minRange)
                || !maxValue.TryGetDouble(out maxRange))
            {
                return false;
            }

            return double.IsFinite(minRange)
                && double.IsFinite(maxRange)
                && minRange <= maxRange;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? BuildUniquenessKey(
        JsonElement record,
        string ruleParameters)
    {
        string[] attributes = ruleParameters.Split(
            ';',
            StringSplitOptions.RemoveEmptyEntries
                | StringSplitOptions.TrimEntries);

        if (attributes.Length == 0)
            return null;

        var key = new StringBuilder();

        foreach (string expression in attributes)
        {
            string attribute = expression;
            string function = string.Empty;
            string normalizeParameter = string.Empty;

            // Supports expressions such as:
            // *NORMALIZE(UWI)
            // *NORMALIZE(UWI,.- )
            // *NORMALIZE14(UWI)
            if (expression.StartsWith('*')
                && expression.Contains('(')
                && expression.EndsWith(')'))
            {
                int openParen = expression.IndexOf('(');
                int closeParen = expression.LastIndexOf(')');

                function = expression[..openParen].Trim();

                string arguments = expression[
                    (openParen + 1)..closeParen];

                using var parser = new TextFieldParser(
                    new StringReader(arguments));

                parser.HasFieldsEnclosedInQuotes = true;
                parser.SetDelimiters(",");

                string[]? parameters = parser.ReadFields();

                if (parameters is null || parameters.Length == 0)
                    return null;

                attribute = parameters[0].Trim();

                if (parameters.Length > 1)
                    normalizeParameter = parameters[1];
            }

            if (!record.TryGetProperty(
                attribute, out JsonElement value)
                || IsMissingValue(value))
            {
                return null;
            }

            string text = GetValueAsString(value);

            if (function.Equals(
                "*NORMALIZE", StringComparison.OrdinalIgnoreCase))
            {
                text = text.NormalizeString(normalizeParameter);
            }
            else if (function.Equals(
                "*NORMALIZE14", StringComparison.OrdinalIgnoreCase))
            {
                text = text.NormalizeString14();
            }
            else if (function.Length > 0)
            {
                // Do not silently interpret an unknown function
                // as a normal attribute.
                return null;
            }

            // Preserve DatabaseManager's original concatenation behavior.
            key.Append(text);
        }

        return key.Length == 0 ? null : key.ToString();
    }


    private static bool IsMissingValue(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return true;

        if (value.ValueKind == JsonValueKind.String)
        {
            string? text = value.GetString()?.Trim();

            if (string.IsNullOrWhiteSpace(text))
                return true;

            if (MissingValueDefinitions.TextValues.Contains(text))
                return true;

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number)
                && MissingValueDefinitions.NumericValues.Contains(number))
                return true;

            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && MissingValueDefinitions.DateValues.Contains(date.Date))
                return true;
        }

        if (value.ValueKind == JsonValueKind.Number
            && decimal.TryParse(value.GetRawText(), NumberStyles.Any, CultureInfo.InvariantCulture, out var numericValue)
            && MissingValueDefinitions.NumericValues.Contains(numericValue))
            return true;

        return false;
    }


    private static string GetValueAsString(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => string.Empty
        };
    }

    private static string? GetRecordIdentifier(JsonElement record)
    {
        if (!record.TryGetProperty("UWI", out JsonElement uwi)
            || uwi.ValueKind is JsonValueKind.Null
                or JsonValueKind.Undefined)
        {
            return null;
        }

        return GetValueAsString(uwi);
    }

    private static bool ValuesAreConsistent(
    JsonElement primary,
    JsonElement reference,
    double tolerance)
    {
        if (primary.ValueKind == JsonValueKind.Number
            && reference.ValueKind == JsonValueKind.Number)
        {
            if (!primary.TryGetDouble(out double primaryNumber)
                || !reference.TryGetDouble(out double referenceNumber))
            {
                return false;
            }

            return Math.Abs(primaryNumber - referenceNumber) <= tolerance;
        }

        if (primary.ValueKind == JsonValueKind.String
            && reference.ValueKind == JsonValueKind.String)
        {
            return string.Equals(
                primary.GetString(),
                reference.GetString(),
                StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsConsistencySkipValue(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Null
            or JsonValueKind.Undefined)
        {
            return true;
        }

        if (value.ValueKind != JsonValueKind.String)
            return false;

        string text = value.GetString()?.Trim() ?? string.Empty;

        return text.Equals("UNKNOWN", StringComparison.OrdinalIgnoreCase)
            || text.Equals("NA", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseTolerance(
    string? parameters,
    out double tolerance)
    {
        tolerance = 0;

        if (string.IsNullOrWhiteSpace(parameters))
            return false;

        try
        {
            using JsonDocument document = JsonDocument.Parse(parameters);

            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !TryGetPropertyIgnoreCase(
                    root, "Tolerance", out JsonElement value)
                || value.ValueKind != JsonValueKind.Number
                || !value.TryGetDouble(out tolerance))
            {
                return false;
            }

            return double.IsFinite(tolerance) && tolerance >= 0;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void AddConsistencyFinding(
        DataQualityEvaluationRequest request,
        DataQualityRule rule,
        JsonElement record,
        int index,
        List<DataQualityFinding> findings,
        string description)
    {
        findings.Add(new DataQualityFinding(
            RuleId: rule.Id.ToString(CultureInfo.InvariantCulture),
            Title: rule.RuleName,
            Description: string.IsNullOrWhiteSpace(rule.RuleDescription)
                ? description
                : $"{rule.RuleDescription} {description}",
            Dimension: DataQualityDimension.Consistency,
            Severity: "Error",
            TableName: request.DataType,
            RecordIndex: index,
            RecordIdentifier: GetRecordIdentifier(record)));
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string propertyName, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (property.Name.Equals(
                    propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }


    private static bool IsNumericAttribute(IReadOnlyList<JsonElement> records, string attribute)
    {
        foreach (JsonElement record in records)
        {
            if (record.TryGetProperty(attribute, out JsonElement value)
                && value.ValueKind is not JsonValueKind.Null
                    and not JsonValueKind.Undefined)
            {
                return value.ValueKind == JsonValueKind.Number;
            }
        }

        return false;
    }


    private static bool TryBuildCompositeKey(
        JsonElement record,
        IReadOnlyList<string> keyAttributes,
        out string key,
        out string missingAttribute)
    {
        var builder = new StringBuilder();

        foreach (string attribute in keyAttributes)
        {
            if (!TryGetPropertyIgnoreCase(
                    record, attribute, out JsonElement value)
                || value.ValueKind is JsonValueKind.Null
                    or JsonValueKind.Undefined)
            {
                key = string.Empty;
                missingAttribute = attribute;
                return false;
            }

            string attributeValue = GetValueAsString(value);

            if (string.IsNullOrWhiteSpace(attributeValue))
            {
                key = string.Empty;
                missingAttribute = attribute;
                return false;
            }

            // Length-prefix values to avoid delimiter collisions.
            builder.Append(attributeValue.Length)
                .Append(':')
                .Append(attributeValue);
        }

        key = builder.ToString();
        missingAttribute = string.Empty;

        return true;
    }

}
