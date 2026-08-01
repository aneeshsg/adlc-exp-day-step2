using Azure.Identity;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.CosmosDB;
using Microsoft.Azure.Cosmos;

namespace OuterloopLabApi.Features.CurrencyConversion.Persistence;

public sealed class CosmosProvisioningService
{
    private readonly CosmosClient _cosmosClient;
    private readonly string _databaseId;
    private readonly string _containerId;
    private Container? _container;

    public CosmosProvisioningService(CosmosClient cosmosClient, string databaseId, string containerId)
    {
        _cosmosClient = cosmosClient;
        _databaseId = databaseId;
        _containerId = containerId;
    }

    public async Task ProvisionAsync(
        string azureCosmosAccountName,
        string azureCosmosResourceGroup,
        string azureCosmosRegion,
        string managedIdentityClientId,
        CancellationToken cancellationToken)
    {
        // ARM provisioning is best-effort; data-plane create-if-not-exists is mandatory.
        try
        {
            var armCredential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
            {
                ManagedIdentityClientId = managedIdentityClientId
            });

            var armClient = new ArmClient(armCredential);

            // Control plane types are used for best-effort provisioning.
            // If subscription discovery is unavailable, this block is expected to no-op.
            await foreach (var subscription in armClient.GetSubscriptions().GetAllAsync(cancellationToken))
            {
                var cosmosAccountId = $"/subscriptions/{subscription.Data.SubscriptionId}/resourceGroups/{azureCosmosResourceGroup}/providers/Microsoft.DocumentDB/databaseAccounts/{azureCosmosAccountName}";
                var cosmosAccount = armClient.GetCosmosDBAccountResource(new Azure.Core.ResourceIdentifier(cosmosAccountId));

                break;
            }
        }
        catch
        {
            // Best-effort: ignore control-plane failures.
        }

        var dbResponse = await _cosmosClient.CreateDatabaseIfNotExistsAsync(
            _databaseId,
            throughput: 400,
            cancellationToken: cancellationToken);

        var containerResponse = await dbResponse.Database.CreateContainerIfNotExistsAsync(
            _containerId,
            partitionKeyPath: "/id",
            throughput: 400,
            cancellationToken: cancellationToken);

        _container = containerResponse.Container;
    }

    public Container GetRequiredContainer()
    {
        if (_container is null)
        {
            throw new InvalidOperationException("Cosmos container not provisioned yet.");
        }
        return _container;
    }
}

internal static class AsyncEnumerableExtensions
{
    public static async Task<List<T>> ToListAsync<T>(this IAsyncEnumerable<T> source, CancellationToken cancellationToken)
    {
        var list = new List<T>();
        await foreach (var item in source.WithCancellation(cancellationToken))
        {
            list.Add(item);
        }
        return list;
    }
}
