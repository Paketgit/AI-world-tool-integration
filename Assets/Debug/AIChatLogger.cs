using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;
using UnityEngine;

internal sealed class AIChatLogger : DelegatingHandler, IAutoFunctionInvocationFilter
{
    private readonly object _fileLock = new();
    private string _logPath;
    private int _requestNumber;
    internal List<string> WorldActions { get; } = new();
    internal string Answer { get; private set; }

    public AIChatLogger() : base(new HttpClientHandler())
    {
    }

    // AIStarter serializes chat turns. All HTTP requests and tool calls in a turn share a file.
    public void Begin(string modelId, string message)
    {
        _logPath = null;
        _requestNumber = 0;
        WorldActions.Clear();
        Answer = null;

        try
        {
            var startedAt = DateTimeOffset.Now;
            var folder = Application.isEditor
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "AI"))
                : Path.Combine(Application.persistentDataPath, "Logs", "AI");
            Directory.CreateDirectory(folder);
            _logPath = Path.Combine(folder, $"{startedAt:yyyy-MM-dd_HH-mm-ss-fff}_{Guid.NewGuid():N}.log");
            Record("Чат с моделью", $"Модель: {modelId}\nСообщение игрока:\n{message}");
        }
        catch (Exception error)
        {
            ReportWriteError(error);
        }
    }

    public void Record(string title, string details)
    {
        lock (_fileLock)
        {
            if (_logPath == null)
                return;

            try
            {
                File.AppendAllText(
                    _logPath, $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] {title}\n{details}\n\n",
                    Encoding.UTF8);
            }
            catch (Exception error)
            {
                ReportWriteError(error);
            }
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var number = Interlocked.Increment(ref _requestNumber);
        await RecordBodyAsync(
            $"HTTP #{number} {request.Method} {request.RequestUri}", request.Content).ConfigureAwait(false);

        try
        {
            var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            await RecordBodyAsync(
                $"HTTP #{number} {(int)response.StatusCode} {response.ReasonPhrase}", response.Content)
                .ConfigureAwait(false);
            return response;
        }
        catch (Exception error)
        {
            Record($"Ошибка HTTP #{number}", error.ToString());
            throw;
        }
    }

    public async Task OnAutoFunctionInvocationAsync(
        AutoFunctionInvocationContext context, Func<AutoFunctionInvocationContext, Task> next)
    {
        var name = $"{context.Function.PluginName}.{context.Function.Name}";
        RecordValue($"Вызов инструмента {name}", () => context.Arguments);
        try
        {
            await next(context);
            object result = context.Result.GetValue<object>();
            RecordValue($"Результат инструмента {name}", () => result);
            if (context.Function.Name == nameof(AIWorldTools.Answer))
                Answer = result as string;
            else if (result is bool success)
            {
                string status = success ? "Выполнено" : "Не выполнено";
                WorldActions.Add($"{status}: {context.Function.Name} {JsonSerializer.Serialize(context.Arguments)}");
            }
        }
        catch (Exception error)
        {
            Record($"Ошибка инструмента {name}", error.ToString());
            throw;
        }
    }

    private async Task RecordBodyAsync(string title, HttpContent content)
    {
        if (_logPath == null)
            return;

        try
        {
            // Chat uses non-streaming responses. ReadAsStringAsync buffers and preserves the body for the SDK.
            var body = content == null ? null : await content.ReadAsStringAsync().ConfigureAwait(false);
            Record(title, body);
        }
        catch (Exception error)
        {
            Record(title, $"Не удалось прочитать тело для лога: {error}");
        }
    }

    private void RecordValue(string title, Func<object> getValue)
    {
        if (_logPath == null)
            return;

        try
        {
            Record(title, JsonSerializer.Serialize(getValue()));
        }
        catch (Exception error)
        {
            Record(title, $"Не удалось сериализовать данные для лога: {error}");
        }
    }

    private void ReportWriteError(Exception error)
    {
        _logPath = null;
        Debug.LogWarning($"AI log: не удалось записать файл. {error.Message}");
    }
}
