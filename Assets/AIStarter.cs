using UnityEngine;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

public class AIStarter {
    private const string ModelId = "qwen2.5-7b";
    private const string WorldInstructions =
        @"Ты управляешь игровой картой Unity. Твоя задача — превращать запросы игрока в реальные изменения мира через доступные инструменты.
        Игрок выбирает тему и его предпочтения. Далее ты абстрактно обустраиваешь мир через доступные тебе запросы.
        Типы карты: берешь из соотвествующей ф-ции.
        Каждый раз сверяйся с картой из соотвествующей ф-ции.
        Если игрок задал тему локации, подбери один или несколько подходящих типов из карты и размести их.
        Если нужно разместить объект, прочитай реестр объектов и карту.
        Выбери существующий свободный Place и передай его ID, ID объекта и координаты в PlaceObject. 

        ВАЖНО
        Выполняй просьбы изменить карту через инструменты. 
        На вопросы и просьбы предложить идею отвечай текстом. 
        Если результат частичный или инструмент сообщает об ошибке, скажи, что получилось и что помешало. 
        Подтверждай только выполненные действия и указывай фактические координаты. 
        Выбор места, явно оставленный игроком, делай самостоятельно. Отвечай на языке игрока.";

    readonly SemaphoreSlim _chatGate = new(1, 1);
    readonly AIChatLogger _chatLogger = new();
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
            modelId: ModelId,                             // для llama-server имя почти не важно
            apiKey: "not-needed",
            endpoint: new Uri("http://127.0.0.1:8080/v1"),  // 8080 и /v1
            httpClient: new HttpClient(_chatLogger));

        // LM Studio:  http://localhost:1234/v1
        // llama.cpp:  http://localhost:8080/v1

        builder.Plugins.AddFromType<AIWorldTools>();
        kernel = builder.Build();
        kernel.AutoFunctionInvocationFilters.Add(_chatLogger);

        chat = kernel.GetRequiredService<IChatCompletionService>();

        settings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };
    }

    public async Task Chat(string message)
    {
        await _chatGate.WaitAsync();
        try
        {
            _chatLogger.Begin(ModelId, message);
            var history = new ChatHistory();
            history.AddSystemMessage(WorldInstructions);
            history.AddUserMessage(message);
            var reply = await chat.GetChatMessageContentAsync(history, settings, kernel);
            _chatLogger.Record("Итоговый ответ", reply.Content);
            Debug.Log($"AI: {reply.Content}");
        }
        catch (Exception error)
        {
            _chatLogger.Record("Ошибка чата", error.ToString());
            if (error is HttpOperationException httpError && !string.IsNullOrWhiteSpace(httpError.ResponseContent))
                Debug.LogError($"AI server HTTP {(int?)httpError.StatusCode}: {httpError.ResponseContent}");
            throw;
        }
        finally
        {
            _chatGate.Release();
        }
    }
}
