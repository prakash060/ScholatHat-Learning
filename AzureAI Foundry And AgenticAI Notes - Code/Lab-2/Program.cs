// dotnet add package Azure.AI.Projects --version 2.1.0-beta.4
// dotnet add package Azure.Identity --version 1.21.0
using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using Azure.Identity;
using OpenAI;
using OpenAI.Conversations;
using OpenAI.Responses;

#pragma warning disable OPENAI001
#pragma warning disable AAIP002 // Required for preview Responses API

const string endpoint = "https://azure-foundry-resource-sh.services.ai.azure.com/api/projects/azure-foundry-project-sh";
const string agentName = "dotnet-chat-agent";
const string stopCommand = "Stop";

// Connect to your project using the endpoint from your project page.
// DefaultAzureCredential can use your Azure CLI identity; run `az login` for local authentication.
AIProjectClient projectClient = new(endpoint: new Uri(endpoint), tokenProvider: new DefaultAzureCredential());

ProjectResponsesClient agentClient = projectClient.ProjectOpenAIClient.GetProjectResponsesClientForAgentEndpoint(agentName);

// Reuse the agent-scoped SDK pipeline for conversations as well as responses.
ProjectConversationsClient conversationClient = new(
    agentClient.Pipeline,
    new ConversationClientOptions { Endpoint = agentClient.Endpoint });
ConversationResource conversation = conversationClient.CreateProjectConversation();

ProjectResponsesClient responseClient =
    projectClient.ProjectOpenAIClient.GetProjectResponsesClientForAgentEndpoint(
        agentName, defaultConversationId: conversation.Id);

Console.WriteLine($"Chat with {agentName}. Type \"{stopCommand}\" to end the conversation.");

while (true)
{
    Console.Write("\nYou: ");
    string? userMessage = Console.ReadLine();

    if (userMessage is null || string.Equals(userMessage.Trim(), stopCommand, StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (string.IsNullOrWhiteSpace(userMessage))
    {
        continue;
    }

    ResponseResult response = responseClient.CreateResponse(userMessage);
    Console.WriteLine($"\n{agentName}: {response.GetOutputText()}");
}

Console.WriteLine("Conversation ended.");