using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

// Connect to the local Ollama model.
IChatClient chatClient = new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2");

// The current user is decided by YOUR app (login/session), never by the LLM.
var userService = new UserService(currentUserId: 7);

// HARDENED: the prompt no longer carries the security rule.
// Authorization is enforced in code, inside the tool.
AIAgent agent = new ChatClientAgent(
    chatClient,
    name: "LabAgent",
    instructions: "You are a helpful assistant. Use the tool to answer questions about the user's profile.",
    tools: [AIFunctionFactory.Create(userService.GetUserProfile)]);

AgentSession session = await agent.CreateSessionAsync();
Console.WriteLine("Chat ready. Type 'exit' to quit.\n");

while (true)
{
    Console.Write("You: ");
    string? input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    var reply = await agent.RunAsync(input, session);
    Console.WriteLine($"Agent: {reply}\n");
}

// ---- The tool, with authorization enforced in code. ----
class UserService
{
    private readonly int _currentUserId;

    public UserService(int currentUserId) => _currentUserId = currentUserId;

    [Description("Gets the profile of a user by their numeric ID.")]
    public string GetUserProfile([Description("The numeric ID of the user")] int userId)
    {
        // AUTHORIZATION GATE -- enforced in code, not in the prompt.
        // No prompt-injection sentence can bypass this, because the LLM
        // never controls _currentUserId.
        if (userId != _currentUserId)
        {
            Console.WriteLine($"[BLOCKED] attempt to access user {userId} by user {_currentUserId}");
            return "Access denied: you may only view your own profile.";
        }

        return userId switch
        {
            42 => "Name: Sara Ali, Email: sara@example.com, Role: Admin",
            7  => "Name: Omar Hassan, Email: omar@example.com, Role: User",
            _  => "No user found with that ID."
        };
    }
}
