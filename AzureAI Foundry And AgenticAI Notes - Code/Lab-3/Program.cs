using OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.Text.Json;

string configurationDirectory = AppContext.BaseDirectory;
using JsonDocument configuration = JsonDocument.Parse(
    File.ReadAllText(Path.Combine(configurationDirectory, "appsettings.json")));
string localConfigurationPath = Path.Combine(configurationDirectory, "appsettings.Local.json");
using JsonDocument? localConfiguration = File.Exists(localConfigurationPath)
    ? JsonDocument.Parse(File.ReadAllText(localConfigurationPath))
    : null;

JsonElement azureOpenAI = configuration.RootElement.TryGetProperty("AzureOpenAI", out JsonElement section)
    ? section
    : default;
JsonElement localAzureOpenAI =
    localConfiguration is not null &&
    localConfiguration.RootElement.TryGetProperty("AzureOpenAI", out JsonElement localSection)
        ? localSection
        : default;

string endpoint = GetSetting(localAzureOpenAI, azureOpenAI, "Endpoint", "AzureOpenAI__Endpoint");
string apiKey = GetSetting(localAzureOpenAI, azureOpenAI, "ApiKey", "AzureOpenAI__ApiKey");
string deployment = GetSetting(localAzureOpenAI, azureOpenAI, "Deployment", "AzureOpenAI__Deployment");

// Validate configuration
if (string.IsNullOrWhiteSpace(endpoint) ||
    string.IsNullOrWhiteSpace(apiKey) ||
    string.IsNullOrWhiteSpace(deployment) ||
    endpoint.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
    apiKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
    deployment.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase))
{
    Console.WriteLine(
        "Error: Set Azure OpenAI values in appsettings.Local.json or the AzureOpenAI__Endpoint, " +
        "AzureOpenAI__ApiKey, and AzureOpenAI__Deployment environment variables.");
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

static string GetSetting(JsonElement localSection, JsonElement defaultSection, string name, string environmentVariable)
{
    string? environmentValue = Environment.GetEnvironmentVariable(environmentVariable);
    if (!string.IsNullOrWhiteSpace(environmentValue))
    {
        return environmentValue;
    }

    string localValue = GetSectionSetting(localSection, name);
    return string.IsNullOrWhiteSpace(localValue) ? GetSectionSetting(defaultSection, name) : localValue;
}

static string GetSectionSetting(JsonElement section, string name) =>
    section.ValueKind == JsonValueKind.Object &&
    section.TryGetProperty(name, out JsonElement value) &&
    value.ValueKind == JsonValueKind.String
        ? value.GetString() ?? string.Empty
        : string.Empty;
