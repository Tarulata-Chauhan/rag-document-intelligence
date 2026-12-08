using Microsoft.SemanticKernel;
using System.ClientModel;
using System.ClientModel.Primitives;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Read LLMConnection ("openai" or "localllm")
var llmConnection = builder.Configuration["LLMConnection"]?.Trim().ToLowerInvariant() ?? "openai";

if (llmConnection == "openai")
{
    var apiKey = builder.Configuration["OpenAI:ApiKey"]
        ?? throw new InvalidOperationException("OpenAI:ApiKey is missing.");
    var modelId = builder.Configuration["OpenAI:ModelId"] ?? "gpt-4o-mini";

    builder.Services.AddOpenAIChatCompletion(
        modelId: modelId,
        apiKey: apiKey);
}
else if (llmConnection == "localllm")
{
    var modelId = builder.Configuration["LocalLLM:ModelId"] ?? "llama3.2:3b";
    var endpoint = builder.Configuration["LocalLLM:Endpoint"] ?? "http://localhost:11434/v1";

    var httpClient = new HttpClient
    {
        Timeout = TimeSpan.FromMinutes(5)
    };

    var clientOptions = new OpenAIClientOptions
    {
        Endpoint = new Uri(endpoint),
        NetworkTimeout = TimeSpan.FromMinutes(5),
        Transport = new HttpClientPipelineTransport(httpClient)
    };

    var openAIClient = new OpenAIClient(new ApiKeyCredential("ollama"), clientOptions);

    builder.Services.AddOpenAIChatCompletion(
        modelId: modelId,
        openAIClient: openAIClient);
}
else
{
    throw new InvalidOperationException($"Unsupported LLMConnection value: '{llmConnection}'. Use 'openai' or 'localllm'.");
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "RAG API V1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();