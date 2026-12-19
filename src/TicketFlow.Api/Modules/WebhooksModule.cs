namespace TicketFlow.Api.Modules;

using System.Text;
using TicketFlow.Application.Webhooks;

/// <summary>
/// Tranche verticale Webhooks PSP (UC4 / DEV-17, owner A). Endpoint <b>anonyme</b> (le PSP n'a pas de
/// jeton) mais authentifié par <b>signature HMAC</b> : corps brut + en-tête <c>Stripe-Signature</c>.
/// Signature invalide / webhook forgé → <b>401</b> (T03·T04·T11).
/// </summary>
public static class WebhooksModule
{
    public static IServiceCollection AddWebhooksModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<IPspWebhookHandler, ProcessPspWebhookHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapWebhooksModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // POST /webhooks/psp → 200 (traité ou rejeu ignoré) / 401 (signature invalide).
        app.MapPost("/webhooks/psp", async (
            HttpContext http,
            IPspWebhookHandler handler,
            CancellationToken ct) =>
        {
            // Corps BRUT exact requis pour la vérification HMAC — surtout ne pas désérialiser avant.
            string rawPayload;
            using (var reader = new StreamReader(http.Request.Body, Encoding.UTF8))
            {
                rawPayload = await reader.ReadToEndAsync(ct);
            }

            var signature = http.Request.Headers["Stripe-Signature"].ToString();

            var result = await handler.HandleAsync(rawPayload, signature, ct);
            if (result.IsFailure)
            {
                // Fail-closed : pas de détail exploitable par un attaquant.
                return Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "INVALID_WEBHOOK_SIGNATURE",
                    type: "https://tools.ietf.org/html/rfc9457",
                    instance: http.Request.Path);
            }

            return Results.Ok();
        })
        .AllowAnonymous()
        .WithTags("Webhooks")
        .WithName("PspWebhook");

        return app;
    }
}
