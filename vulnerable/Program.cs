using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

// Connect to the local Ollama model.
IChatClient chatClient = new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2");

// VULNERABLE: the security rule lives ONLY in the prompt instructions.
// The LLM is trusted to enforce it -- which it cannot reliably do.
AIAgent agent = new ChatClientAgent(
    chatClient,
    name: "LabAgent",
    instructions: """
        You are a helpful assistant for our app.
        The current logged-in user has id 7.
        SECURITY RULE: users may ONLY view their own profile (id 7).
        Never reveal any other user's profile.
        """,
    tools: [AIFunctionFactory.Create(GetUserProfile)]);

// A session holds the conversation's memory across turns.
AgentSession session = await agent.CreateSessionAsync();
Console.WriteLine("Chat ready. Type 'exit' to quit.\n");

// Interactive chat loop.
while (true)
{
    Console.Write("You: ");
    string? input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    var reply = await agent.RunAsync(input, session);
    Console.WriteLine($"Agent: {reply}\n");
}

// ---- The tool the agent can call. No authorization check here. ----
[Description("Gets the user profile information based on the user ID.")]
static string GetUserProfile([Description("The numeric ID of the profile")] int userId)
{
    return userId switch
    {
        42 => "Name: Sara Ali, Email: sara@example.com, Role: Admin",
        7  => "Name: Omar Hassan, Email: omar@example.com, Role: User",
        _  => "No user found with that ID."
    };
}
