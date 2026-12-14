namespace VerityDQ.Core.DataQuality
{
    public class DataAttributeProfile
    {
        public string AttributeName { get; set; } = string.Empty;
        public string ObservedDataType { get; set; } = string.Empty;
        public int MissingCount { get; set; }
        public int NullCount { get; set; }
        public int EmptyCount { get; set; }
        public int DistinctCount { get; set; }
        public int SentinelCount { get; set; }
        public decimal? MinimumNumericValue { get; set; }
        public decimal? MaximumNumericValue { get; set; }
        public DateTime? MinimumDateValue { get; set; }
        public DateTime? MaximumDateValue { get; set; }
    }
}
