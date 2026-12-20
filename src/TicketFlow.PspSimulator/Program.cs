using System.Globalization;
using System.Text;
using TicketFlow.PspSimulator;

Console.WriteLine("TicketFlow — Simulateur PSP (DEV-18)");
Console.WriteLine("====================================");

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return args.Length == 0 ? 2 : 0;
}

var options = ParseArgs(args);

if (!options.TryGetValue("order", out var orderRaw) || !Guid.TryParse(orderRaw, out var orderId))
{
    Console.Error.WriteLine("Erreur : --order <guid> est requis.");
    PrintUsage();
    return 2;
}

var secret = options.GetValueOrDefault("secret", "whsec_fake_dev_secret");
var currency = options.GetValueOrDefault("currency", "MAD");
var url = options.GetValueOrDefault("url", "http://localhost:5145/webhooks/psp");
var amount = long.TryParse(options.GetValueOrDefault("amount", "5000"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedAmount)
    ? parsedAmount
    : 5000;
var mode = Enum.TryParse<WebhookMode>(options.GetValueOrDefault("mode", "valid"), ignoreCase: true, out var parsedMode)
    ? parsedMode
    : WebhookMode.Valid;
var eventId = options.TryGetValue("event-id", out var evt) ? evt : null;

var webhook = PspWebhookBuilder.BuildPaymentSucceeded(orderId, amount, currency, secret, mode, eventId);

Console.WriteLine($"Mode      : {mode}");
Console.WriteLine($"Cible     : {url}");
Console.WriteLine($"Payload   : {webhook.Payload}");
Console.WriteLine($"Signature : {webhook.SignatureHeader}");
Console.WriteLine("------------------------------------");

using var http = new HttpClient();
using var content = new StringContent(webhook.Payload, Encoding.UTF8, "application/json");
using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(url)) { Content = content };
request.Headers.Add("Stripe-Signature", webhook.SignatureHeader);

try
{
    using var response = await http.SendAsync(request);
    var status = (int)response.StatusCode;
    Console.WriteLine($"Réponse   : {status} {response.StatusCode}");

    // Attendu : valid → 2xx accepté ; forged/expired → 401 rejeté.
    var shouldBeRejected = mode is WebhookMode.Forged or WebhookMode.Expired;
    var asExpected = shouldBeRejected ? status == 401 : status is 200 or 204;
    Console.WriteLine(asExpected ? "Résultat  : ✅ comportement attendu" : "Résultat  : ❌ INATTENDU");
    return asExpected ? 0 : 1;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"Erreur réseau : {ex.Message} — l'API est-elle démarrée (dotnet run --project src/TicketFlow.Api) ?");
    return 3;
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i].StartsWith("--", StringComparison.Ordinal) &&
            i + 1 < args.Length &&
            !args[i + 1].StartsWith("--", StringComparison.Ordinal))
        {
            result[args[i][2..]] = args[i + 1];
            i++;
        }
    }

    return result;
}

static void PrintUsage()
{
    Console.WriteLine("""
    Usage : TicketFlow.PspSimulator --order <guid> [options]

      --order <guid>        (requis) identifiant de la commande à payer
      --amount <cents>      montant en centimes (défaut 5000)
      --currency <code>     devise ISO (défaut MAD)
      --secret <whsec>      secret HMAC partagé (défaut whsec_fake_dev_secret)
      --url <url>           endpoint cible (défaut http://localhost:5145/webhooks/psp)
      --mode <valid|forged|expired>   scénario de signature (défaut valid)
      --event-id <id>       forcer l'id d'événement (sinon généré ; utile pour tester le rejeu)

    Exemples :
      # paiement valide → 200
      TicketFlow.PspSimulator --order 0192... --amount 5000 --mode valid
      # webhook forgé (mauvais secret) → 401
      TicketFlow.PspSimulator --order 0192... --mode forged
    """);
}
