using System.Net;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using OuterloopLabApi.Features.CurrencyConversion;
using OuterloopLabApi.Features.CurrencyConversion.Persistence;
using OuterloopLabApi.Features.CurrencyConversion.Provider;

var builder = WebApplication.CreateBuilder(args);

// Known Constraints: read configuration exclusively from runtime environment variables.
builder.Configuration.Sources.Clear();
builder.Configuration.AddEnvironmentVariables();

string GetRequiredEnv(string key)
{
    var value = builder.Configuration[key];
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Missing required environment variable '{key}'.");
    }
    return value;
}

// Azure Cosmos + Managed Identity (token-based auth only).
var managedIdentityClientId = GetRequiredEnv("AZURE_MANAGED_IDENTITY_CLIENT_ID");
var cosmosUri = new Uri(GetRequiredEnv("COSMOS_DB_URI"));
var cosmosDatabase = GetRequiredEnv("COSMOS_DB_DATABASE");
var cosmosContainer = GetRequiredEnv("COSMOS_DB_CONTAINER");
var cosmosAccountName = GetRequiredEnv("COSMOS_DB_ACCOUNT_NAME");
var cosmosResourceGroup = GetRequiredEnv("COSMOS_DB_RESOURCE_GROUP");
var cosmosRegion = GetRequiredEnv("COSMOS_DB_REGION");

var credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions
{
    ManagedIdentityClientId = managedIdentityClientId
});

var cosmosClient = new CosmosClient(cosmosUri.ToString(), credential);

builder.Services.AddSingleton(cosmosClient);
builder.Services.AddSingleton(new CosmosProvisioningService(cosmosClient, cosmosDatabase, cosmosContainer));
builder.Services.AddSingleton<IConversionAuditRepository, CosmosConversionAuditRepository>();

// External provider configuration.
var currencyApiBaseUrl = builder.Configuration["CURRENCY_API_BASE_URL"];
if (string.IsNullOrWhiteSpace(currencyApiBaseUrl))
{
    currencyApiBaseUrl = "https://frankfurter.dev";
}

currencyApiBaseUrl = currencyApiBaseUrl.TrimEnd('/');

builder.Services.AddHttpClient<IFxRateProvider, FrankfurterFxRateProvider>(client =>
{
    client.BaseAddress = new Uri(currencyApiBaseUrl);
});

builder.Services.AddScoped<ConversionService>();

// Add services for OpenAPI (optional, kept from template).
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Data-plane Cosmos provisioning must complete before serving requests.
var cosmosProvisioning = app.Services.GetRequiredService<CosmosProvisioningService>();
await cosmosProvisioning.ProvisionAsync(
    cosmosAccountName,
    cosmosResourceGroup,
    cosmosRegion,
    managedIdentityClientId,
    app.Lifetime.ApplicationStopping);

app.MapPost("/api/conversions", async (ConversionRequestDto dto, ConversionService service, CancellationToken cancellationToken) =>
{
    try
    {
        var response = await service.ConvertAndStoreAsync(dto, cancellationToken);
        return Results.Ok(response);
    }
    catch (BadHttpRequestException ex)
    {
        return Results.Problem(title: "Invalid conversion request", detail: ex.Message, statusCode: (int)HttpStatusCode.BadRequest);
    }
    catch (CurrencyProviderException ex)
    {
        return Results.Problem(title: "Currency provider unavailable", detail: ex.Message, statusCode: (int)HttpStatusCode.ServiceUnavailable);
    }
});

app.MapGet("/api/conversions/{auditId}", async (string auditId, ConversionService service, CancellationToken cancellationToken) =>
{
    var result = await service.GetStoredAsync(auditId, cancellationToken);
    if (result is null)
    {
        return Results.Problem(title: "Audit record not found", statusCode: (int)HttpStatusCode.NotFound);
    }
    return Results.Ok(result);
});

app.Run();
