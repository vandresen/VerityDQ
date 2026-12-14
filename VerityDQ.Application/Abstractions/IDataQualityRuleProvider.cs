using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Abstractions
{
    public interface IDataQualityRuleProvider
    {
        Task<IReadOnlyList<DataQualityRule>> GetRulesAsync(string dataType, CancellationToken cancellationToken = default);

        Task SaveRulesAsync(IReadOnlyList<DataQualityRule> rules, CancellationToken cancellationToken = default);
    }
}
