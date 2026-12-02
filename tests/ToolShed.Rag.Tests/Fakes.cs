using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace ToolShed.Rag.Tests;

/// <summary>
/// Atrapa modelu embeddingów: „worek słów”. Każde słowo trafia na jedną z 3072 pozycji (hash), wektor jest normalizowany.
/// Nie rozumie znaczenia (to robi prawdziwy model), ale wspólne słowa dają podobne wektory: wystarczy do testów bez sieci.
/// </summary>
public sealed class FakeEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    public int Calls { get; private set; }
    public int Texts { get; private set; }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        Calls++;
        var result = new GeneratedEmbeddings<Embedding<float>>();
        foreach (var v in values)
        {
            Texts++;
            result.Add(new Embedding<float>(Vectorize(v)));
        }
        return Task.FromResult(result);
    }

    public static float[] Vectorize(string text)
    {
        var v = new float[KnowledgeChunk.Dimensions];
        foreach (Match m in Regex.Matches(text.ToLowerInvariant(), @"\p{L}{3,}"))
            v[(int)((uint)StableHash(m.Value) % (uint)v.Length)] += 1f;
        var norm = MathF.Sqrt(v.Sum(x => x * x));
        if (norm > 0) for (var i = 0; i < v.Length; i++) v[i] /= norm;
        return v;
    }

    private static int StableHash(string s)
    {
        unchecked
        {
            var h = 17;
            foreach (var c in s) h = h * 31 + c;
            return h;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
    public void Dispose() { }
}

/// <summary>Atrapa modelu czatu: zapamiętuje wiadomości i zwraca stałą odpowiedź.</summary>
public sealed class FakeChatClient(string answer = "Kosiarka kosztuje 60 zł za dzień [1].") : IChatClient
{
    public List<ChatMessage> LastMessages { get; } = new();

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        LastMessages.Clear();
        LastMessages.AddRange(messages);
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
    public void Dispose() { }
}
