namespace TicketFlow.Infrastructure.Payments;

using Microsoft.Extensions.DependencyInjection;
using TicketFlow.Application.Ordering;

/// <summary>
/// Enregistrement de la passerelle de paiement (DEV-16). Avec une clé Stripe → passerelle réelle ;
/// sinon → passerelle factice (dev/CI/tests sans secret). La clé vient de la configuration
/// (env / Azure Key Vault), jamais du code.
/// </summary>
public static class PaymentsServiceCollectionExtensions
{
    public static IServiceCollection AddPayments(this IServiceCollection services, string? stripeSecretKey)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (!string.IsNullOrWhiteSpace(stripeSecretKey))
        {
            services.AddScoped<IPaymentGateway>(_ => new StripePaymentGateway(stripeSecretKey));
        }
        else
        {
            services.AddScoped<IPaymentGateway, FakePaymentGateway>();
        }

        return services;
    }
}
