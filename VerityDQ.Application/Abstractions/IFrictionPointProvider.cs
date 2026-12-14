using System;
using System.Collections.Generic;
using System.Text;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Application.Abstractions
{
    public interface IFrictionPointProvider
    {
        Task<IReadOnlyList<FrictionPointDefinition>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<FrictionPointDefinition>> GetByDataTypeAsync(string dataType, CancellationToken cancellationToken = default);
    }
}
