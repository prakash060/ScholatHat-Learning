using DotNetEnv;
using OpenAI;
using OpenAI.Conversations;
using OpenAI.Responses;
using Azure.AI.Projects;
using Azure.AI.Extensions.OpenAI;
using Azure.Identity; 

Env.Load();


Console.WriteLine("✅ Connected to Azure AI Foundry successfully!");
#pragma warning disable OPENAI001 // Required for preview Responses API
#pragma warning disable AAIP002 // Required for preview Responses API

const string endPoint = "https://azure-foundry-resource-sh.services.ai.azure.com/api/projects/azure-foundry-project-sh";
const string agentName = "aws-info-agent";
const string userMessage = "What is Azure AI Foundry?";


// Connect to your project using the endpoint from your project page.
// DefaultAzureCredential can use your Azure CLI identity; run `az login` for local authentication.
AIProjectClient projectClient = new(endpoint: new Uri(endPoint), tokenProvider: new DefaultAzureCredential());

ProjectResponsesClient agentClient =
    projectClient.ProjectOpenAIClient.GetProjectResponsesClientForAgentEndpoint(agentName);

// Reuse the agent-scoped SDK pipeline for conversations as well as responses.
ProjectConversationsClient conversationClient = new(
    agentClient.Pipeline, new ConversationClientOptions { Endpoint = agentClient.Endpoint });

ConversationResource conversation = conversationClient.CreateProjectConversation();

ProjectResponsesClient responseClient =
    projectClient.ProjectOpenAIClient.GetProjectResponsesClientForAgentEndpoint(
        agentName, defaultConversationId: conversation.Id);

ResponseResult response = responseClient.CreateResponse(userMessage);

Console.WriteLine(response.GetOutputText());

//string endpoint = Environment.GetEnvironmentVariable("AZURE_AI_ENDPOINT")!;
//string apiKey = Environment.GetEnvironmentVariable("AZURE_AI_API_KEY")!;
//string model = Environment.GetEnvironmentVariable("AZURE_AI_MODEL")!;

//var client = new ResponsesClient(
//           new ApiKeyCredential(apiKey),
//           new ResponsesClientOptions
//           {
//               Endpoint = new Uri(endpoint)
//           });

//var options = new CreateResponseOptions
//{
//    Model = model
//};

//options.InputItems.Add(
//    ResponseItem.CreateUserMessageItem(
//        "Explain what Azure AI Foundry is in simple words."
//    ));

//var result = await client.CreateResponseAsync(options);

//Console.WriteLine(
//    "\n=== GPT-4.1 Response (ScholarHat - Lab1) ===\n"
//);

//Console.WriteLine(result.Value.GetOutputText());


