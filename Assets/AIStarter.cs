using UnityEngine;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

public class AIStarter {
    private const string ModelId = "qwen2.5-7b";
    internal static readonly Uri Endpoint = new("http://127.0.0.1:8080/v1");
    public static event Action<List<Vector2Int>> AIGetAnswer;
    private const string WorldInstructions =
        @"Ты управляешь игровой картой Unity через инструменты AIWorldTools. В начале запроса тебе переданы актуальная карта и реестр.

        Тема локации — просьба построить мир. Придумай короткий замысел или историю и заполни ВСЮ карту чанками подходящими под эту тему. Если игрок просит придумать и построить, сразу используй инструменты для строительства.

        SetChunkType меняет тип чанка по X и Z. Если игрок оставил выбор за тобой, выбери пустой чанк из карты.
        PlaceObjectInChunk ставит объект в свободный Place чанка по X и Z. Используй его для нового чанка, сразу после успешного SetChunkType.
        PlaceObject ставит объект в конкретный Place. Для него нужны только placeId из карты и objectId из реестра. После смены чанка перечитай карту, если требуется точный placeId.

        Выполни все запрошенные операции. Например, «тема озеро и поставь куда-то камень» требует двух вызовов: SetChunkType с Lake на пустом чанке, затем PlaceObjectInChunk со StoneBoulder на тех же координатах.
        Проверяй результат каждого вызова. Если инструмент вернул false, используй карту и реестр, чтобы исправить параметры или выбрать другое разрешённое игроком место. Используй только известные координаты, типы и ID.

        На вопросы, идеи и просьбы дать совет без изменений вызывай Answer на языке игрока. При строительстве можешь вызвать Answer после всех действий, чтобы рассказать замысел. Фактический результат Unity сообщает сама.";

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
            endpoint: Endpoint,
            httpClient: new HttpClient(_chatLogger));

        // LM Studio:  http://localhost:1234/v1
        // llama.cpp:  http://localhost:8080/v1

        builder.Plugins.AddFromType<AIWorldTools>();
        kernel = builder.Build();
        kernel.AutoFunctionInvocationFilters.Add(_chatLogger);

        chat = kernel.GetRequiredService<IChatCompletionService>();

        settings = new OpenAIPromptExecutionSettings
        {
            Temperature = 0,
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(options: new FunctionChoiceBehaviorOptions
            {
                AllowParallelCalls = false
            })
        };
    }

    public async Task Chat(string message)
    {
        await _chatGate.WaitAsync();
        try
        {
            _chatLogger.Begin(ModelId, message);
            var objects = await kernel.InvokeAsync(nameof(AIWorldTools), nameof(AIWorldTools.GetAllRegistredObject));
            var history = await CreateHistory(message, objects);
            var reply = await chat.GetChatMessageContentAsync(history, settings, kernel);
            _chatLogger.Record("Текст модели", reply.Content);

            if (_chatLogger.WorldActions.Count == 0 && string.IsNullOrWhiteSpace(_chatLogger.Answer))
            {
                history.AddUserMessage("Продолжи исходный запрос. Для изменения мира вызови нужный инструмент. " +
                    "Для вопроса или идеи без изменений вызови Answer.");
                reply = await chat.GetChatMessageContentAsync(history, settings, kernel);
                _chatLogger.Record("Текст модели после повторной попытки", reply.Content);
            }

            int remainingChunks = await FillEmptyChunks(message, objects);
            string report = _chatLogger.WorldActions.Count > 0
                ? string.Join("\n", _chatLogger.WorldActions)
                : "Карта без изменений.";
            if (!string.IsNullOrWhiteSpace(_chatLogger.Answer))
                report += $"\n{_chatLogger.Answer}";
            else if (_chatLogger.WorldActions.Count == 0)
                report += "\nМодель не вызвала инструмент действия или ответа.";
            if (remainingChunks > 0)
                report += $"\nОсталось свободных пустых чанков: {remainingChunks}.";

            _chatLogger.Record("Итоговый ответ", report);
            Debug.Log($"AI: {report}");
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

    private async Task<ChatHistory> CreateHistory(string message, FunctionResult objects)
    {
        var map = await kernel.InvokeAsync(nameof(AIWorldTools), nameof(AIWorldTools.GetTreeOfChunks));
        var history = new ChatHistory();
        history.AddSystemMessage($"{WorldInstructions}\n\nТекущая карта:\n{map}\nРеестр объектов:\n{objects}");
        history.AddUserMessage(message);
        return history;
    }

    private async Task<int> FillEmptyChunks(string message, FunctionResult objects)
    {
        var emptyChunks = new List<Vector2Int>();
        AIGetAnswer?.Invoke(emptyChunks);

        while (emptyChunks.Count > 0)
        {
            int previousCount = emptyChunks.Count;
            string coordinates = string.Join(", ", emptyChunks.Select(chunk => $"({chunk.x}, {chunk.y})"));
            string request = $"{message}\n\nПродолжи с учётом исходного запроса и актуальной карты. " +
                $"Заполни все свободные пустые чанки по координатам (X, Z): {coordinates}. " +
                "Для каждого вызови SetChunkType с подходящим зарегистрированным типом, кроме Empty. " +
                "Сохрани остальные чанки и уже размещённые объекты.";
            var history = await CreateHistory(request, objects);
            var reply = await chat.GetChatMessageContentAsync(history, settings, kernel);
            _chatLogger.Record("Текст модели после запроса на заполнение чанков", reply.Content);

            emptyChunks.Clear();
            AIGetAnswer?.Invoke(emptyChunks);
            if (emptyChunks.Count >= previousCount)
                break;
        }

        return emptyChunks.Count;
    }
}
