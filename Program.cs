using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI;
using PersonalAssistant.Agents;
using PersonalAssistant.Data;
using PersonalAssistant.Models;
using PersonalAssistant.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var openAiApiKey = builder.Configuration["OpenAI:ApiKey"] ?? throw new InvalidOperationException("OpenAI:ApiKey is required.");
var openAiChatModel = builder.Configuration["OpenAI:ChatModel"] ?? "gpt-4o-mini";
var openAiEmbeddingModel = builder.Configuration["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small";

var openAiClient = new OpenAIClient(openAiApiKey);
OpenAI.Chat.ChatClient chatClient = openAiClient.GetChatClient(openAiChatModel);

builder.Services.AddChatClient(chatClient.AsIChatClient());

builder.Services.AddSingleton(openAiClient);

builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
{
    var client = sp.GetRequiredService<OpenAIClient>();

    return client
        .GetEmbeddingClient("text-embedding-3-small")
        .AsIEmbeddingGenerator();
});

builder.Services.AddHttpClient<UrlExtractor>();
builder.Services.AddSingleton<PdfExtractor>();
builder.Services.AddSingleton<TextChunker>();
builder.Services.AddScoped<IEmbeddingService, OpenAiEmbeddingService>();
builder.Services.AddScoped<IRagService, RagService>();
builder.Services.AddScoped<IDocumentIngestionService, DocumentIngestionService>();

builder.Services.Configure<RagOptions>(builder.Configuration.GetSection("Rag"));
builder.Services.AddScoped<RagChatAgent>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Personal Assistant API");
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();