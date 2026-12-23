namespace TicketFlow.Integration.Tests;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ai;

/// <summary>
/// Tests du handler du chatbot d'assistance client (purpose <c>assistant-answer</c>) :
/// mappage de la réponse LLM et plafonnement des suggestions, repli gracieux quand la passerelle
/// échoue, et rejet d'un message vide. Utilise une fausse passerelle (aucun appel réseau réel).
/// </summary>
public sealed class AssistantHandlerTests
{
    private sealed class FakeLlmGateway : ILlmGateway
    {
        private readonly bool _ok;
        private readonly AssistantReply? _reply;

        public FakeLlmGateway(bool ok, AssistantReply? reply)
        {
            _ok = ok;
            _reply = reply;
        }

        public LlmRequest? LastRequest { get; private set; }

        public Task<LlmResult<T>> AskAsync<T>(LlmRequest request, CancellationToken ct = default)
        {
            LastRequest = request;
            var value = (T?)(object?)_reply;
            return Task.FromResult(new LlmResult<T>(_ok, value, _ok ? null : "unavailable"));
        }
    }

    [Fact]
    public async Task Ask_WhenGatewaySucceeds_MapsAnswer_CapsSuggestions_UsesAssistantPurpose()
    {
        var reply = new AssistantReply("Votre billet est un QR signé.", ["a", "b", "c", "d"]);
        var gateway = new FakeLlmGateway(ok: true, reply: reply);
        var handler = new AskAssistantHandler(gateway);

        var result = await handler.AskAsync(new AskAssistantQuery("Comment marche mon billet ?"));

        Assert.False(result.IsFailure);
        Assert.True(result.Value!.UsedAi);
        Assert.Equal("Votre billet est un QR signé.", result.Value.Answer);
        Assert.Equal(3, result.Value.Suggestions.Count); // plafonné à 3
        Assert.Equal(LlmPurposes.AssistantAnswer, gateway.LastRequest!.Purpose);
    }

    [Fact]
    public async Task Ask_WhenGatewayFails_ReturnsGracefulFallback_NotUsedAi()
    {
        var gateway = new FakeLlmGateway(ok: false, reply: null);
        var handler = new AskAssistantHandler(gateway);

        var result = await handler.AskAsync(new AskAssistantQuery("Une question"));

        Assert.False(result.IsFailure);
        Assert.False(result.Value!.UsedAi);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.Answer));
    }

    [Fact]
    public async Task Ask_WhenMessageBlank_Fails()
    {
        var gateway = new FakeLlmGateway(ok: true, reply: new AssistantReply("x", []));
        var handler = new AskAssistantHandler(gateway);

        var result = await handler.AskAsync(new AskAssistantQuery("   "));

        Assert.True(result.IsFailure);
        Assert.Equal("ASSISTANT_EMPTY_MESSAGE", result.ErrorCode);
    }
}
