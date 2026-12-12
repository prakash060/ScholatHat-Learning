using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Text.Json;

using JsonDocument configuration = JsonDocument.Parse(
    File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json")));

JsonElement azureOpenAI = configuration.RootElement.TryGetProperty("AzureOpenAI", out JsonElement section)
    ? section
    : default;

string endpoint = GetSetting(azureOpenAI, "Endpoint");
string apiKey = GetSetting(azureOpenAI, "ApiKey");
string deployment = GetSetting(azureOpenAI, "Deployment");

// Validate configuration
if (string.IsNullOrWhiteSpace(endpoint) ||
    string.IsNullOrWhiteSpace(apiKey) ||
    string.IsNullOrWhiteSpace(deployment))
{
    Console.WriteLine("Error: Missing Azure OpenAI configuration values.");
    return;
}

Console.WriteLine("Connecting to Azure OpenAI...\n");

try
{
    ChatClient client = new(
        model: deployment,
        credential: new ApiKeyCredential(apiKey),
        options: new OpenAIClientOptions
        {
            Endpoint = new Uri(endpoint)
        });

    ClientResult<ChatCompletion> response = client.CompleteChat(
    [
        new SystemChatMessage("You are an Azure AI trainer who explains concepts in simple language with practical examples."
        ),
        new UserChatMessage("Explain Azure AI Foundry.")
    ]);

    Console.WriteLine("===== GPT-5 Response =====\n");

    foreach (ChatMessageContentPart part in response.Value.Content)
    {
        Console.Write(part.Text);
    }

    Console.WriteLine("\n\n==========================");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

Console.WriteLine("\nPress any key to exit...");
Console.ReadKey();

static string GetSetting(JsonElement section, string name) =>
    section.ValueKind == JsonValueKind.Object && section.TryGetProperty(name, out JsonElement value)
        ? value.GetString() ?? string.Empty
        : string.Empty;
