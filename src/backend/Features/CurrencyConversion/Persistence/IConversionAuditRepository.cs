using System.Threading;
using System.Threading.Tasks;

namespace OuterloopLabApi.Features.CurrencyConversion.Persistence;

public interface IConversionAuditRepository
{
    Task<string> AddAsync(ConversionAuditEntity entity, CancellationToken cancellationToken);
    Task<ConversionAuditEntity?> GetByIdAsync(string id, CancellationToken cancellationToken);
}
