namespace TicketFlow.Infrastructure.Payments;

using Microsoft.Extensions.DependencyInjection;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Enregistrement de la passerelle de paiement (DEV-16/17). Avec une clé Stripe → passerelle réelle ;
/// sinon → passerelle factice (dev/CI/tests sans secret). Les clés viennent de la configuration
/// (env / Azure Key Vault), jamais du code.
/// </summary>
public static class PaymentsServiceCollectionExtensions
{
    public static IServiceCollection AddPayments(
        this IServiceCollection services,
        string? stripeSecretKey,
        string? stripeWebhookSecret)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (!string.IsNullOrWhiteSpace(stripeSecretKey))
        {
            services.AddScoped<IPaymentGateway>(_ => new StripePaymentGateway(stripeSecretKey, stripeWebhookSecret));
        }
        else
        {
            services.AddScoped<IPaymentGateway>(_ => new FakePaymentGateway(stripeWebhookSecret));
        }

        return services;
    }
}
