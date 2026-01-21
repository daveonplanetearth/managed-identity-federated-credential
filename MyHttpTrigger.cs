using Azure.Core;
using Azure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace dotnet;

public class MyHttpTrigger
{
    private readonly ILogger<MyHttpTrigger> _logger;

    public MyHttpTrigger(ILogger<MyHttpTrigger> logger)
    {
        _logger = logger;
    }

    [Function("MyHttpTrigger")]
    public IActionResult Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequest req)
    {
        // federated identity credential on an application
        // https://learn.microsoft.com/en-us/entra/workload-id/workload-identity-federation-config-app-trust-managed-identity?tabs=microsoft-entra-admin-center%2Cdotnet

        // Audience value must be one of the below values depending on the target cloud:
        // - Entra ID Global cloud: api://AzureADTokenExchange
        // - Entra ID US Government: api://AzureADTokenExchangeUSGov
        // - Entra ID China operated by 21Vianet: api://AzureADTokenExchangeChina
        string miAudience = "api://AzureADTokenExchange";

        // Create an assertion with the managed identity access token, so that it can be
        // exchanged for an app token. Client ID is passed here. Alternatively, either
        // object ID or resource ID can be passed.
        ManagedIdentityCredential miCredential = new(
            ManagedIdentityId.FromUserAssignedClientId("fc41af01-8399-4ed6-bd9a-ec088fa01423"));
        TokenRequestContext tokenRequestContext = new([$"{miAudience}/.default"]);
        ClientAssertionCredential clientAssertionCredential = new(
            "c09fdf59-0e4a-4c49-be3e-b4e07314b892",
            "8580f768-db74-4c7e-8107-8d08cf15aeda",
            async _ =>
                (await miCredential
                    .GetTokenAsync(tokenRequestContext)
                    .ConfigureAwait(false)).Token
        );

        _logger.LogInformation("Acquired token: {TokenType}", clientAssertionCredential.GetToken(new TokenRequestContext([$"api://8580f768-db74-4c7e-8107-8d08cf15aeda/.default"])).Token);

        _logger.LogInformation("C# HTTP trigger function processed a request.");
        return new OkObjectResult("Welcome to Azure Functions!");
    }
}
