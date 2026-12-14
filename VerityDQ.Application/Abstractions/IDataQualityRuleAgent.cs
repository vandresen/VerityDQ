using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Abstractions
{
    public interface IDataQualityRuleAgent
    {
        Task<IReadOnlyList<DataQualityRule>> GenerateRulesAsync(
            string dataType,
            DataQualityProfile dataProfile,
            IReadOnlyList<DataQualityRule> existingRules,
            IReadOnlyList<string> attributes,
            IReadOnlyCollection<string> keyAttributes,
            bool hasReferenceData,
            string apiKey,
            string model,
            CancellationToken cancellationToken = default);
    }
}
