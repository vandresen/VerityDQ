using System;
using System.Collections.Generic;
using System.Text;

namespace VerityDQ.Core.DataQuality
{
    public class PriorityAttributeDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> DataAttributes { get; set; } = [];
        public bool IsMandatory { get; set; }
        public int DisplayOrder { get; set; }
        public string Source { get; set; } = string.Empty;
    }
}
