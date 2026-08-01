using Microsoft.Azure.Cosmos;

namespace OuterloopLabApi.Features.CurrencyConversion.Persistence;

public sealed class CosmosConversionAuditRepository : IConversionAuditRepository
{
    private readonly CosmosProvisioningService _provisioning;

    public CosmosConversionAuditRepository(CosmosProvisioningService provisioning)
    {
        _provisioning = provisioning;
    }

    public async Task<string> AddAsync(ConversionAuditEntity entity, CancellationToken cancellationToken)
    {
        var container = _provisioning.GetRequiredContainer();
        await container.CreateItemAsync(entity, new PartitionKey(entity.PartitionKey), cancellationToken: cancellationToken);
        return entity.Id;
    }

    public async Task<ConversionAuditEntity?> GetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var container = _provisioning.GetRequiredContainer();
        try
        {
            var response = await container.ReadItemAsync<ConversionAuditEntity>(id, new PartitionKey(id), cancellationToken: cancellationToken);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }
}
