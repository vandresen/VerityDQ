namespace VerityDQ.Core.DataQuality
{
    public class FrictionPointDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> Applicability { get; set; } = [];
        public string Source { get; set; } = string.Empty;
        public AssessmentReadiness AssessmentReadiness { get; set; }
    }

    public enum AssessmentReadiness
    {
        Ready,
        RequiresData,
        RequiresCapability
    }
}
