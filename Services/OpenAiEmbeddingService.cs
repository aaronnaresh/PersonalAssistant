using Microsoft.Extensions.Options;
using OpenAI;
using PersonalAssistant.Models;

namespace PersonalAssistant.Services;

public class OpenAIEmbeddingOptions
{
    public string Model { get; set; } = "text-embedding-3-small";
}

public class OpenAiEmbeddingService(
    OpenAIClient openAIClient,
    IOptions<OpenAIEmbeddingOptions> options,
    IOptions<RagOptions> ragOptions) : IEmbeddingService
{
    private readonly string _model = options.Value.Model;
    private readonly int _outputDimensionality = ragOptions.Value.EmbeddingDimension;

    public async Task<float[]> GenerateEmbeddingAsync(string text)
    {
        var embeddingClient = openAIClient.GetEmbeddingClient(_model);

        var response = await embeddingClient.GenerateEmbeddingAsync(text);

        return response.Value.ToFloats().ToArray();
    }

    public async Task<IList<float[]>> GenerateEmbeddingsAsync(IList<string> texts)
    {
        var results = new List<float[]>();

        foreach (var text in texts)
        {
            results.Add(await GenerateEmbeddingAsync(text));
        }

        return results;
    }
}