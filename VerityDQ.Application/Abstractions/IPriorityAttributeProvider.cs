using System;
using System.Collections.Generic;
using System.Text;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Abstractions
{
    public interface IPriorityAttributeProvider
    {
        Task<IReadOnlyList<PriorityAttributeDefinition>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PriorityAttributeDefinition>> GetByDataTypeAsync(string dataType, CancellationToken cancellationToken = default);
    }
}
