
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Text.Json;
using VerityDQ.Application.Abstractions;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Agents
{
    public sealed class DataQualityRuleAgent : IDataQualityRuleAgent
    {
        private readonly IFrictionPointProvider _frictionPointProvider;
        private readonly IPriorityAttributeProvider _priorityAttributeProvider;
        private readonly IRuleCatalogProvider _ruleCatalogProvider;

        public DataQualityRuleAgent(IFrictionPointProvider frictionPointProvider, IPriorityAttributeProvider priorityAttributeProvider,
            IRuleCatalogProvider ruleCatalogProvider)
        {
            _frictionPointProvider = frictionPointProvider;
            _priorityAttributeProvider = priorityAttributeProvider;
            _ruleCatalogProvider = ruleCatalogProvider;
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

            var frictionPoints = (await _frictionPointProvider.GetByDataTypeAsync(dataType, cancellationToken))
                .Where(f => f.AssessmentReadiness == AssessmentReadiness.Ready)
                .ToList();
            var priorityAttributes = await _priorityAttributeProvider.GetByDataTypeAsync(dataType, cancellationToken);
            var ruleCatalogJson = await _ruleCatalogProvider.GetCatalogJsonAsync(cancellationToken);

            var kernelBuilder = Kernel.CreateBuilder();
            kernelBuilder.AddOpenAIChatCompletion(modelId: model, apiKey: apiKey);
            var kernel = kernelBuilder.Build();

            var chatService = kernel.Services.GetRequiredService<IChatCompletionService>();

            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var existingRulesJson = JsonSerializer.Serialize(existingRules, jsonOptions);
            var attributesJson = JsonSerializer.Serialize(attributes, jsonOptions);
            var keyAttributesJson = JsonSerializer.Serialize(keyAttributes, jsonOptions);
            var profileJson = JsonSerializer.Serialize(dataProfile, jsonOptions);
            var frictionPointsJson = JsonSerializer.Serialize(frictionPoints.Select(f => new { f.Id, f.Description, f.Applicability }),
                jsonOptions);
            var priorityAttributesJson = JsonSerializer.Serialize(priorityAttributes, jsonOptions);

            var history = new ChatHistory();


            history.AddSystemMessage("""
                You are the autonomous data quality discovery agent for VerityDQ.

                Your purpose is to discover meaningful data quality assessments by analyzing
                the supplied DQM friction points, priority attributes, data profile,
                available attributes, rule catalog, and existing rules.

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
                6. Do not invent business requirements from statistical patterns.
                7. Every proposed rule must have a defensible justification.
                8. Rule functions, their parameters, and their formats are defined in the
                   RULE FUNCTION CATALOG in the user message. Follow it exactly.
                9. Every rule must trace to a supplied friction point.

                KEY ATTRIBUTE HANDLING:

                1. Key attributes are supplied dynamically for the selected data source.
                2. Never assume that a particular attribute name is universally a key.
                3. Exclude supplied key attributes from Completeness discovery only.
                   Key attributes are assumed to be populated.
                4. Key attributes may be relevant to other assessments when justified.
                5. Key attributes are used to match records in the current data source and reference data source, so
                   Consistency rules are never proposed for them.
                6. Do not propose numerical range, statistical distribution, or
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

                4. Every supplied friction point has already been screened as assessable.
                   Each proposed rule must trace to a specific friction point. Never approximate a friction point using a
                   different attribute or function.

                5. Do not invent executable rules for assessments that cannot
                   be supported by the supplied data and available functions.

                6. Do not confuse business concepts with physical database attributes.

                7. When reference data is available, generate exactly one Consistency rule
                   for each non-key physical attribute that is either:
                   a) mapped to a priority attribute in PRIORITY ATTRIBUTES, covered by a
                      friction point that requires priority attributes to be consistent
                      with the reference source, or
                   b) named or clearly identified by a supplied friction point that
                      requires that specific attribute to be consistent with the
                      reference source.
                   Do not generate Consistency rules for any other attribute. Cite the
                   priority attribute ID or friction point ID in the RuleDescription.

                8. When regional or approved business limits are not available, use the
                   profiler's observed range as a provisional assessment range.

                9. Generate a ValidityRange rule when the friction point, available
                    attribute, and profiler statistics support that assessment.

                10. Clearly identify profiler-derived limits as provisional in the
                    RuleDescription. Do not represent them as established regional
                    or business standards.

                                    
                COMPLETENESS RULE DISCOVERY:

                1. Evaluate all supplied priority attributes and friction points
                   for Completeness requirements.

                2. Every mandatory priority attribute must have a Completeness rule.

                3. Use the data profile to examine missing, null, empty, and
                   sentinel values.

                4. Generate a Completeness rule for a nonmandatory priority attribute only
                   when a supplied friction point requires it. Never generate Completeness
                   rules for attributes that are not mapped to a priority attribute.

                5. Do not generate Completeness rules for key attributes merely
                   because they are identifiers.

                6. Generate Completeness rules only for available physical
                   attributes.

                7. Do not duplicate existing Completeness rules.

                8. Rule descriptions should explain why the attribute must
                   contain a meaningful value.
                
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

                8. Do not use Validity to assess missing, null, empty, or sentinel values.
                   These conditions belong to Completeness assessments.

                SELF-CHECK:

                Before returning, if reference data is available, confirm that every
                Consistency rule traces to a priority attribute or a friction point
                that requires it, that no key attribute has one, and that each attribute
                whose ObservedDataType is Number has a Tolerance. Remove or correct any
                that do not qualify.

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

                RULE FUNCTION CATALOG:
                {ruleCatalogJson}

                EXISTING RULES:
                {existingRulesJson}

                DISCOVERY OBJECTIVE:

                1. Evaluate every supplied friction point applicable to the selected data type.
                   Do not overlook a friction point simply because other assessments
                   have already been identified.

                2. For each friction point, identify the physical attributes it applies to.
                   If it concerns priority attributes, use the DataAttributes listed in
                   PRIORITY ATTRIBUTES. Otherwise, use the attributes in AVAILABLE
                   ATTRIBUTES that the friction point names or clearly describes. If no
                   attribute can be identified, produce no rule for it.

                3. Determine which data quality assessments are required to address
                   each friction point.

                4. Generate supported assessments that trace to a supplied friction point or
                   priority attribute requirement.

                5. For range-related friction points, examine the corresponding profiler
                   statistics and generate ValidityRange rules when supported.

                6. For reference-related friction points, generate Consistency rules
                   when reference data is available.

                7. Do not invent requirements, attributes, functions, or parameters.

                8. Return only new candidate rules that are not already represented
                   by existing rules. All generated rules must have Active = "N".
                
                """);

            var settings = new OpenAIPromptExecutionSettings { Temperature = 0.1 };
            var response = await chatService.GetChatMessageContentAsync(history, settings, cancellationToken: cancellationToken);

            if (string.IsNullOrWhiteSpace(response.Content))
                return Array.Empty<DataQualityRule>();

            var proposedRules = JsonSerializer.Deserialize<List<DataQualityRule>>(response.Content, jsonOptions)
                ?? new List<DataQualityRule>();

            var filteredRules = proposedRules.Where(r => r is not null && (hasReferenceData ||
                (!string.Equals(r.RuleType, "Consistency", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(r.RuleFunction, "Consistency", StringComparison.OrdinalIgnoreCase))) &&
                !(keyAttributes.Contains(r.DataAttribute ?? string.Empty, StringComparer.OrdinalIgnoreCase) &&
                string.Equals(r.RuleType, "Completeness", StringComparison.OrdinalIgnoreCase))
                ).ToList();

            return filteredRules.ToList();
        }

    }
}
