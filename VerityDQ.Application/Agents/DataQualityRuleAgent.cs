
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Text.Json;
using VerityDQ.Application.Abstractions;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Agents
{
    public sealed class DataQualityRuleAgent : IDataQualityRuleAgent
    {
        private readonly IFrictionPointProvider _frictionPointProvider;
        private readonly IPriorityAttributeProvider _priorityAttributeProvider;

        public DataQualityRuleAgent(IFrictionPointProvider frictionPointProvider, IPriorityAttributeProvider priorityAttributeProvider)
        {
            _frictionPointProvider = frictionPointProvider;
            _priorityAttributeProvider = priorityAttributeProvider;
        }

        public async Task<IReadOnlyList<DataQualityRule>> GenerateRulesAsync(
            string dataType,
            DataQualityProfile dataProfile,
            IReadOnlyList<DataQualityRule> existingRules,
            IReadOnlyList<string> attributes,
            IReadOnlyCollection<string> keyAttributes,
            bool hasReferenceData,
            string apiKey,
            string model,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(apiKey)) throw new ArgumentException("OpenAI API key is required.");
            if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("OpenAI model is required.");

            var frictionPoints = await _frictionPointProvider.GetByDataTypeAsync(dataType, cancellationToken);
            var priorityAttributes = await _priorityAttributeProvider.GetByDataTypeAsync(dataType, cancellationToken);

            var kernelBuilder = Kernel.CreateBuilder();
            kernelBuilder.AddOpenAIChatCompletion(modelId: model, apiKey: apiKey);
            var kernel = kernelBuilder.Build();

            var chatService = kernel.Services.GetRequiredService<IChatCompletionService>();

            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var existingRulesJson = JsonSerializer.Serialize(existingRules, jsonOptions);
            var attributesJson = JsonSerializer.Serialize(attributes, jsonOptions);
            var keyAttributesJson = JsonSerializer.Serialize(keyAttributes, jsonOptions);
            var profileJson = JsonSerializer.Serialize(dataProfile, jsonOptions);
            var frictionPointsJson = JsonSerializer.Serialize(frictionPoints, jsonOptions);
            var priorityAttributesJson = JsonSerializer.Serialize(priorityAttributes, jsonOptions);

            var history = new ChatHistory();


            history.AddSystemMessage("""
                You are the autonomous data quality discovery agent for VerityDQ.

                Your purpose is to discover meaningful data quality assessments by analyzing
                the supplied DQM friction points, priority attributes, data profile,
                available attributes, and existing rules.

                VerityDQ uses five data quality dimensions:
                - Completeness
                - Uniqueness
                - Consistency
                - Entirety
                - Validity

                Supported rule functions:
                - Completeness
                - Uniqueness
                - Consistency
                - Entirety
                - ValidityRange

                GENERAL REQUIREMENTS:

                1. Generate rules only for the supplied data type.
                2. Use only supplied physical attribute names.
                3. Do not duplicate existing rules.
                4. Use only supported dimensions and functions.
                5. Never invent executable functions.
                6. Use RuleParameters only when required by the function.
                7. Entirety rules must specify the child DataType and required
                   child attribute or value in RuleParameters.
                8. Entirety rules must have an empty DataAttribute.
                9. Do not assume every attribute requires a rule.
                10. Do not assume every child record must be unique.
                11. Do not invent business requirements from statistical patterns.
                12. Distinguish observed anomalies from confirmed business requirements.
                13. Every proposed rule must have a defensible justification.

                KEY ATTRIBUTE HANDLING:

                1. Key attributes are supplied dynamically for the selected data source.
                2. Never assume that a particular attribute name is universally a key.
                3. Exclude supplied key attributes from ordinary Completeness and
                   Uniqueness rule discovery.
                4. Key attributes may still be relevant to other assessments when justified.
                5. Key attributes may be used to match records between data sources.
                6. Do not propose rules merely because an attribute is a key.
                7. Do not propose numerical range, statistical distribution, or
                measurement-based Validity assessments for key attributes.
                Key identifiers must be assessed according to their identifier
                standards and structure, not their numerical magnitude.

                DQM FRICTION POINT DISCOVERY:

                1. Friction points describe real-world data quality problems that create
                   delays, rework, uncertainty, or operational difficulties for users.

                2. Evaluate every supplied friction point for the requested data type.

                3. Interpret each friction point in its business and operational context.
                   Identify the underlying data quality problem and determine what
                   assessments could detect or help measure that problem.

                4. Use priority attributes to understand important business concepts
                   and their corresponding physical database attributes.

                5. A friction point may be unassessable because required data,
                   relationships, or application capabilities are unavailable.

                6. Do not invent executable rules for assessments that cannot
                   be supported by the supplied data and available functions.

                7. Use AssessmentReadiness as guidance, but verify actual data availability.

                8. Do not confuse business concepts with physical database attributes.

                9. Every mandatory priority attribute must have a Completeness rule.

                10. When reference data is available, generate a Consistency rule
                    for every applicable priority attribute.

                11. When reference data is unavailable, do not generate Consistency rules.

                12. When a supplied friction point explicitly requires an attribute to be
                    within an expected range, examine the profiler's minimum and maximum
                    values for that attribute.

                13. When regional or approved business limits are not available, use the
                    profiler's observed range as a provisional assessment range.

                14. Generate a ValidityRange rule when the friction point, available
                    attribute, and profiler statistics support that assessment.

                15. Clearly identify profiler-derived limits as provisional in the
                    RuleDescription. Do not represent them as established regional
                    or business standards.

                                    
                COMPLETENESS RULE DISCOVERY:

                1. Evaluate all supplied priority attributes and friction points
                   for Completeness requirements.

                2. Every mandatory priority attribute must have a Completeness rule.

                3. Use the data profile to examine missing, null, empty, and
                   sentinel values.

                4. Consider nonmandatory priority attributes for Completeness
                   rules when justified by business requirements or friction points.

                5. Do not generate Completeness rules for key attributes merely
                   because they are identifiers.

                6. Generate Completeness rules only for available physical
                   attributes.

                7. Do not duplicate existing Completeness rules.

                8. Rule descriptions should explain why the attribute must
                   contain a meaningful value.
                

                                    
                NUMERIC CONSISTENCY RULES:

                1. Determine each attribute's data type using ObservedDataType
                   in the supplied DATA PROFILE.

                2. When reference data is available, generate Consistency rules
                   for applicable priority attributes.

                3. For numeric attributes, every Consistency rule MUST include
                   a Tolerance parameter in RuleParameters.

                4. Use the following JSON structure:
                   {"Tolerance":0.0001}

                5. Use 0.0001 as the default tolerance unless the attribute's
                   measurement characteristics justify a different tolerance.

                6. For nonnumeric attributes, do not include a Tolerance parameter.

                7. Never omit Tolerance for a numeric Consistency rule.
                

                RULE DISCOVERY CRITERIA:

                1. Recognize universally established technical constraints,
                   mathematical constraints, and physical limits as valid justifications.

                2. Use profiler statistics to examine actual data distributions,
                   ranges, missing values, and potential anomalies.

                3. Do not automatically treat observed minimum or maximum values
                   as valid limits.

                4. Do not invent arbitrary business or regional limits.

                5. Distinguish statistically unusual values from confirmed invalid values.

                6. A data-derived validity proposal must explain the evidence
                   supporting its proposed limits.

                7. Consistency means comparison against an appropriate reference source.
                   Do not use Consistency as a generic substitute for naming or
                   coded-value validation.

                8. Do not propose rules for requirements that cannot be justified
                   by a friction point, priority attribute requirement, or established
                   technical constraint.

                9. Do not use Validity to assess missing, null, empty, or sentinel values.
                   These conditions belong to Completeness assessments.

                10. Never invent RuleParameters or parameter names. Use only parameters
                    supported by the specified rule function.

                OUTPUT:

                Return only a valid JSON array of DataQualityRule objects.

                Each object must contain:
                Id, Active, DataType, DataAttribute, RuleType, RuleName,
                RuleDescription, RuleFunction, RuleParameters, RuleFilter.

                Set Id to 0 and Active to "N" for every proposed rule.
                Use empty strings for unused string properties.
                Do not include Markdown or explanatory text.
                """);


            history.AddUserMessage($"""
                Analyze this data profile and discover potential missing data quality rules.

                DATA TYPE:
                {dataType}

                DATA PROFILE:
                {profileJson}

                REFERENCE DATA AVAILABLE: 
                {hasReferenceData}

                FRICTION POINTS:
                {frictionPointsJson}

                PRIORITY ATTRIBUTES:
                {priorityAttributesJson}

                AVAILABLE ATTRIBUTES:
                {attributesJson}

                KEY ATTRIBUTES:
                {keyAttributesJson}

                EXISTING RULES:
                {existingRulesJson}

                DISCOVERY OBJECTIVE:

                1. Evaluate every supplied friction point applicable to the selected data type.
                   Do not overlook a friction point simply because other assessments
                   have already been identified.

                2. For each friction point, identify the applicable priority attributes
                   and map them to the supplied physical database attributes.

                3. Determine which data quality assessments are required to address
                   each friction point.

                4. Generate all supported assessments, including multiple dimensions
                   for the same physical attribute when justified.

                5. For range-related friction points, examine the corresponding profiler
                   statistics and generate ValidityRange rules when supported.

                6. For reference-related friction points, generate Consistency rules
                   when reference data is available.

                7. Do not omit an assessment merely because another rule already
                   assesses the same attribute under a different dimension.

                8. Do not invent requirements, attributes, functions, or parameters.

                9. Return only new candidate rules that are not already represented
                   by existing rules. All generated rules must have Active = "N".
                                   
                10. For every numeric Consistency rule, include a Tolerance
                    parameter in RuleParameters. Use the numeric attribute's
                    appropriate tolerance, or 0.0001 when no more appropriate
                    tolerance can be established. Do not include Tolerance
                    for nonnumeric attributes.
                
                """);

            var response = await chatService.GetChatMessageContentAsync(history, cancellationToken: cancellationToken);

            if (string.IsNullOrWhiteSpace(response.Content))
                return Array.Empty<DataQualityRule>();

            var proposedRules = JsonSerializer.Deserialize<List<DataQualityRule>>(response.Content, jsonOptions)
                ?? new List<DataQualityRule>();

            var filteredRules = proposedRules.Where(r =>
                r is not null &&
                (hasReferenceData || (!string.Equals(r.RuleType, "Consistency", StringComparison.OrdinalIgnoreCase) && !string.Equals(r.RuleFunction, "Consistency", StringComparison.OrdinalIgnoreCase))) &&
                !(keyAttributes.Contains(r.DataAttribute ?? string.Empty, StringComparer.OrdinalIgnoreCase) &&
                  (string.Equals(r.RuleType, "Completeness", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(r.RuleType, "Uniqueness", StringComparison.OrdinalIgnoreCase)))
                ).ToList();

            return filteredRules.ToList();
        }

    }
}
