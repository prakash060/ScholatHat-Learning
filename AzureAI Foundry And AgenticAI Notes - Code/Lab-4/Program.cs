using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DotNetEnv;

LoadEnvironmentFile();

string projectEndpoint = GetRequiredSetting("AZURE_AI_ENDPOINT").TrimEnd('/');
string model = GetRequiredSetting("AZURE_AI_MODEL");
string tenantId = GetRequiredSetting("AZURE_TENANT_ID");
string clientId = GetRequiredSetting("AZURE_CLIENT_ID");
string clientSecret = GetRequiredSetting("AZURE_CLIENT_SECRET");

if (!Uri.TryCreate(projectEndpoint, UriKind.Absolute, out Uri? projectUri) ||
    projectUri.Scheme != Uri.UriSchemeHttps ||
    !projectUri.AbsolutePath.StartsWith("/api/projects/", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "AZURE_AI_ENDPOINT must be an HTTPS Foundry project endpoint ending in /api/projects/<project-name>.");
}

using HttpClient httpClient = new();

string accessToken = await GetAccessTokenAsync(httpClient, tenantId, clientId, clientSecret);
string responseText;
try
{
    responseText = await GetModelResponseAsync(
        httpClient,
        new Uri($"{projectEndpoint}/openai/v1/responses"),
        accessToken,
        model,
        "AWS in two statements");
}
catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Forbidden)
{
    Console.Error.WriteLine(
        "The service principal needs the Foundry User role (formerly Azure AI User) on this project.");
    Console.Error.WriteLine(ex.Message);
    Environment.ExitCode = 1;
    return;
}

Console.WriteLine("Azure AI Foundry response:");
Console.WriteLine(responseText);

static void LoadEnvironmentFile()
{
    foreach (string startPath in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
    {
        DirectoryInfo? directory = new(startPath);
        while (directory is not null)
        {
            string envPath = Path.Combine(directory.FullName, ".env");
            if (File.Exists(envPath))
            {
                Env.Load(envPath);
                return;
            }

            directory = directory.Parent;
        }
    }
}

static string GetRequiredSetting(string name)
{
    string? value = Environment.GetEnvironmentVariable(name);
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException(
            $"Missing required setting '{name}'. Set it in Lab-4/.env or the deployment environment.");
    }

    return value;
}

static async Task<string> GetAccessTokenAsync(
    HttpClient httpClient,
    string tenantId,
    string clientId,
    string clientSecret)
{
    using FormUrlEncodedContent tokenRequestContent = new(new Dictionary<string, string>
    {
        ["client_id"] = clientId,
        ["client_secret"] = clientSecret,
        ["scope"] = "https://ai.azure.com/.default",
        ["grant_type"] = "client_credentials"
    });

    using HttpResponseMessage tokenResponse = await httpClient.PostAsync(
        $"https://login.microsoftonline.com/{Uri.EscapeDataString(tenantId)}/oauth2/v2.0/token",
        tokenRequestContent);

    if (!tokenResponse.IsSuccessStatusCode)
    {
        throw new HttpRequestException(
            $"Microsoft Entra token request failed with status {(int)tokenResponse.StatusCode} " +
            $"({tokenResponse.ReasonPhrase}).",
            null,
            tokenResponse.StatusCode);
    }

    using JsonDocument tokenDocument = JsonDocument.Parse(
        await tokenResponse.Content.ReadAsStringAsync());

    if (!tokenDocument.RootElement.TryGetProperty("access_token", out JsonElement accessToken) ||
        string.IsNullOrWhiteSpace(accessToken.GetString()))
    {
        throw new InvalidOperationException("The Microsoft Entra token response did not contain an access token.");
    }

    return accessToken.GetString()!;
}

static async Task<string> GetModelResponseAsync(
    HttpClient httpClient,
    Uri responseUri,
    string accessToken,
    string model,
    string prompt)
{
    using HttpRequestMessage request = new(HttpMethod.Post, responseUri);
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    request.Content = new StringContent(
        JsonSerializer.Serialize(new { model, input = prompt }),
        Encoding.UTF8,
        "application/json");

    using HttpResponseMessage response = await httpClient.SendAsync(request);
    if (!response.IsSuccessStatusCode)
    {
        string errorBody = await response.Content.ReadAsStringAsync();
        string errorDetails = ExtractErrorDetails(errorBody);
        throw new HttpRequestException(
            $"Azure AI Foundry request failed with status {(int)response.StatusCode} " +
            $"({response.ReasonPhrase}). {errorDetails}",
            null,
            response.StatusCode);
    }

    using JsonDocument responseDocument = JsonDocument.Parse(
        await response.Content.ReadAsStringAsync());

    return ExtractOutputText(responseDocument.RootElement);
}

static string ExtractErrorDetails(string errorBody)
{
    try
    {
        using JsonDocument errorDocument = JsonDocument.Parse(errorBody);
        JsonElement error = errorDocument.RootElement;

        if (error.TryGetProperty("error", out JsonElement nestedError))
        {
            error = nestedError;
        }

        string? code = error.TryGetProperty("code", out JsonElement codeElement)
            ? codeElement.GetString()
            : null;
        string? message = error.TryGetProperty("message", out JsonElement messageElement)
            ? messageElement.GetString()
            : null;

        if (!string.IsNullOrWhiteSpace(code) || !string.IsNullOrWhiteSpace(message))
        {
            return $"Azure detail: {code} {message}".Trim();
        }
    }
    catch (JsonException)
    {
        return "Azure returned a non-JSON error body.";
    }

    return "Azure did not provide additional error details.";
}

static string ExtractOutputText(JsonElement response)
{
    List<string> textParts = [];

    if (response.TryGetProperty("output", out JsonElement output) &&
        output.ValueKind == JsonValueKind.Array)
    {
        foreach (JsonElement item in output.EnumerateArray())
        {
            if (!item.TryGetProperty("content", out JsonElement content) ||
                content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement part in content.EnumerateArray())
            {
                if (part.TryGetProperty("type", out JsonElement type) &&
                    type.GetString() == "output_text" &&
                    part.TryGetProperty("text", out JsonElement text) &&
                    text.ValueKind == JsonValueKind.String)
                {
                    textParts.Add(text.GetString()!);
                }
            }
        }
    }

    if (textParts.Count == 0)
    {
        throw new InvalidOperationException("Azure AI Foundry returned no output text.");
    }

    return string.Join(Environment.NewLine, textParts);
}
