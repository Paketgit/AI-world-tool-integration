using UnityEngine;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.ComponentModel;
using System;
using System.Threading.Tasks;

public class AIStarter {
    ChatHistory history;
    IChatCompletionService chat;
    Kernel kernel;
    OpenAIPromptExecutionSettings settings;

    public AIStarter()
    {
        Start();
    }

    private void Start() {
        var builder = Kernel.CreateBuilder();

        builder.AddOpenAIChatCompletion(
            modelId: "qwen2.5-7b",                          // для llama-server имя почти не важно
            apiKey: "not-needed",
            endpoint: new Uri("http://127.0.0.1:8080/v1")); // 8080 и /v1

        // LM Studio:  http://localhost:1234/v1
        // llama.cpp:  http://localhost:8080/v1

        builder.Plugins.AddFromType<AIWorldTools>();
        kernel = builder.Build();

        chat = kernel.GetRequiredService<IChatCompletionService>();
        history = new ChatHistory();

        settings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),   // авто-вызов инструментов
            MaxTokens = 4096
        };
    }

    public async Task Chat(string message)
    {
        history.AddUserMessage(message);
        var reply = await chat.GetChatMessageContentAsync(history, settings, kernel);
        Debug.Log($"AI: {reply.Content}");
        history.AddAssistantMessage(reply.Content!);
    }
}