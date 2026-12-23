using System;
using System.Collections.Generic;
using System.Text;

namespace VerityDQ.Application.Abstractions
{
    public interface IRuleCatalogProvider
    {
        Task<string> GetCatalogJsonAsync(CancellationToken cancellationToken = default);
    }
}
