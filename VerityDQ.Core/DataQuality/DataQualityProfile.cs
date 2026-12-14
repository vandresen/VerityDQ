namespace VerityDQ.Core.DataQuality
{
    public class DataQualityProfile
    {
        public string DataType { get; set; } = string.Empty;
        public int RecordCount { get; set; }
        public List<DataAttributeProfile> Attributes { get; set; } = new();
    }
}
