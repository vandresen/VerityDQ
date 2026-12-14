using System;
using System.Collections.Generic;
using System.Text;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Extensions
{
    public static class DataQualityRuleExtensions
    {
        public static List<DataQualityRule> ForDataType(
            this IEnumerable<DataQualityRule>? rules,
            string dataType)
        {
            if (rules is null)
                return new List<DataQualityRule>();

            return rules
                .Where(r => string.Equals(
                    r.DataType, dataType, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}
