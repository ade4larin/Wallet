using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Wallet.Infrastructure;

public sealed class SwaggerExamplesOperationFilter : IOperationFilter
{
    private const string RegisterExample =
        """{"username":"ada","email":"ada@example.com","password":"password123","pin":"1234"}""";
    private const string LoginExample =
        """{"email":"ada@example.com","password":"password123"}""";
    private const string ForgotPasswordExample =
        """{"email":"ada@example.com"}""";
    private const string ResetPasswordExample =
        """{"token":"ONE_TIME_RESET_TOKEN","newPassword":"newPassword123"}""";
    private const string FundExample =
        """{"amount":100000}""";
    private const string TransferExample =
        """{"accountNumber":"7391028465","amount":50000,"pin":"1234","narration":"Lunch"}""";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var parameterInterface in operation.Parameters ?? [])
        {
            if (parameterInterface is not OpenApiParameter parameter)
            {
                continue;
            }

            if (parameter.Name == "accountNumber")
            {
                parameter.Description = "Exactly 10 digits.";
                parameter.Example = JsonNode.Parse("\"7391028465\"");
            }
            else if (parameter.Name == "page")
            {
                parameter.Description = "Page number; must be at least 1.";
                parameter.Example = JsonNode.Parse("1");
            }
            else if (parameter.Name == "pageSize")
            {
                parameter.Description = "Page size; between 1 and 50.";
                parameter.Example = JsonNode.Parse("20");
            }
        }

        if (context.MethodInfo.Name is nameof(Controllers.WalletController.Fund)
            or nameof(Controllers.TransfersController.Transfer))
        {
            operation.Parameters ??= new List<IOpenApiParameter>();
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "Idempotency-Key",
                In = ParameterLocation.Header,
                Required = true,
                Description = "Unique key used to prevent duplicate money movement.",
                Example = JsonNode.Parse("\"fund-request-001\"")
            });
        }

        var example = context.MethodInfo.Name switch
        {
            nameof(Controllers.AuthController.Register) => RegisterExample,
            nameof(Controllers.AuthController.Login) => LoginExample,
            nameof(Controllers.AuthController.ForgotPassword) => ForgotPasswordExample,
            nameof(Controllers.AuthController.ResetPassword) => ResetPasswordExample,
            nameof(Controllers.WalletController.Fund) => FundExample,
            nameof(Controllers.TransfersController.Transfer) => TransferExample,
            _ => null
        };

        if (example is not null && operation.RequestBody?.Content is not null)
        {
            foreach (var mediaType in operation.RequestBody.Content.Values)
            {
                if (mediaType.Schema is OpenApiSchema schema)
                {
                    schema.Example = JsonNode.Parse(example);
                }
            }
        }

        if (operation.Responses?.TryGetValue("200", out var successResponse) == true
            && successResponse?.Content is not null)
        {
            foreach (var mediaType in successResponse.Content.Values)
            {
                if (mediaType.Schema is not OpenApiSchema schema)
                {
                    continue;
                }

                schema.Example = context.MethodInfo.Name switch
                {
                    nameof(Controllers.AuthController.Register) =>
                        JsonNode.Parse("""{"username":"ada","email":"ada@example.com","accountNumber":"4829107356"}"""),
                    nameof(Controllers.AuthController.Login) =>
                        JsonNode.Parse("""{"expiresAtUtc":"2026-12-06T10:05:21+00:00"}"""),
                    nameof(Controllers.AccountsController.GetMyAccount) =>
                        JsonNode.Parse("""{"username":"ada","accountNumber":"4829107356","balance":250000}"""),
                    nameof(Controllers.AccountsController.Lookup) =>
                        JsonNode.Parse("""{"accountNumber":"4829107356","accountName":"ada"}"""),
                    nameof(Controllers.TransfersController.Transfer) =>
                        JsonNode.Parse("""{"reference":"TRF-0b2f8f10f35a4c4f9d4d7ea3cfc9b41a","amount":50000,"recipientName":"tunde","recipientAccountNumber":"7391028465","newBalance":200000,"createdAt":"2026-12-06T09:05:21+00:00"}"""),
                    nameof(Controllers.WalletController.Fund) =>
                        JsonNode.Parse("""{"reference":"FUND-42e7c1a2f64b4e5a8e8ceac12c9f31b7","amount":100000,"newBalance":350000,"createdAt":"2026-12-06T09:05:21+00:00"}"""),
                    nameof(Controllers.TransactionsController.GetHistory) =>
                        JsonNode.Parse("""{"items":[{"reference":"TRF-0b2f8f10f35a4c4f9d4d7ea3cfc9b41a","type":"Transfer","direction":"Debit","amount":50000,"balanceAfter":200000,"narration":"Lunch","status":"Success","counterpartyName":"tunde","counterpartyAccountNumber":"7391028465","createdAt":"2026-12-06T09:05:21+00:00"}],"page":1,"pageSize":20,"totalCount":1}"""),
                    _ => null
                };
            }
        }
    }
}
