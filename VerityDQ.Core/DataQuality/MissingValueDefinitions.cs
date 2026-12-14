using System;
using System.Collections.Generic;
using System.Text;

namespace VerityDQ.Core.DataQuality
{
    public static class MissingValueDefinitions
    {
        public static readonly IReadOnlySet<string> TextValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "UNKNOWN", "NA" };
        public static readonly IReadOnlySet<decimal> NumericValues = new HashSet<decimal> { -99999.000000000m };
        public static readonly IReadOnlySet<DateTime> DateValues = new HashSet<DateTime> { new DateTime(1900, 1, 1) };
    }
}
