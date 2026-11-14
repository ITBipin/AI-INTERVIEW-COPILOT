using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AIInterviewCopilot.Application.Interfaces;

namespace AIInterviewCopilot.Infrastructure.Rag;

public class LocalVectorStore : IVectorStore
{
    private readonly ConcurrentBag<(DocumentChunk Chunk, float[] Vector)> _chunks = new();

    public Task AddChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken = default)
    {
        foreach (var chunk in chunks)
        {
            var vector = ComputeEmbedding(chunk.Text);
            _chunks.Add((chunk, vector));
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SearchResultItem>> SearchSimilarAsync(string query, int maxResults = 5, CancellationToken cancellationToken = default)
    {
        var queryVector = ComputeEmbedding(query);
        var results = new List<SearchResultItem>();

        foreach (var item in _chunks)
        {
            float score = CosineSimilarity(queryVector, item.Vector);
            if (score > 0.05f) // minimum relevance threshold
            {
                results.Add(new SearchResultItem(item.Chunk, score));
            }
        }

        var sorted = results
            .OrderByDescending(r => r.Score)
            .Take(maxResults)
            .ToList();

        return Task.FromResult<IReadOnlyList<SearchResultItem>>(sorted);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _chunks.Clear();
        return Task.CompletedTask;
    }

    private static float[] ComputeEmbedding(string text)
    {
        // 128-dimensional dense semantic feature vector
        const int dims = 128;
        var vector = new float[dims];
        var words = Regex.Split(text.ToLowerInvariant(), @"\W+").Where(w => w.Length > 2);

        foreach (var w in words)
        {
            int hash = Math.Abs(w.GetHashCode());
            int idx = hash % dims;
            vector[idx] += 1.0f;
        }

        // Normalize
        float sumSquares = 0f;
        for (int i = 0; i < dims; i++) sumSquares += vector[i] * vector[i];
        float norm = MathF.Sqrt(sumSquares);
        if (norm > 0.0001f)
        {
            for (int i = 0; i < dims; i++) vector[i] /= norm;
        }

        return vector;
    }

    private static float CosineSimilarity(float[] v1, float[] v2)
    {
        float dot = 0f;
        for (int i = 0; i < v1.Length; i++)
        {
            dot += v1[i] * v2[i];
        }
        return Math.Clamp(dot, 0f, 1f);
    }
}

