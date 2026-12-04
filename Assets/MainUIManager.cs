using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using Stopwatch = System.Diagnostics.Stopwatch;

public class MainUIManager : MonoBehaviour {
    [SerializeField] TextMeshProUGUI _message;
    [SerializeField] TextMeshProUGUI _responseTime;
    [SerializeField] TextMeshProUGUI _modelStatus;

    private Coroutine _modelStatusRefresh;
    private Stopwatch _latestRequest;
    private long _displayedTenths;

    [Serializable]
    private sealed class ServerProperties
    {
        public string model_path;
        public bool is_sleeping;
        public GenerationSettings default_generation_settings;
    }

    [Serializable]
    private sealed class GenerationSettings
    {
        public int n_ctx;
    }

    private void OnEnable()
    {
        if (_modelStatus)
            _modelStatusRefresh = StartCoroutine(RefreshModelStatus());
    }

    private void OnDisable()
    {
        if (_modelStatusRefresh != null)
        {
            StopCoroutine(_modelStatusRefresh);
            _modelStatusRefresh = null;
        }
    }

    private IEnumerator RefreshModelStatus()
    {
        var propertiesUri = new Uri(AIStarter.Endpoint, "./props");
        var refreshDelay = new WaitForSecondsRealtime(3);

        while (_modelStatus)
        {
            using (var request = UnityWebRequest.Get(propertiesUri))
            {
                request.timeout = 2;
                yield return request.SendWebRequest();

                if (!_modelStatus)
                    yield break;

                _modelStatus.text = request.result switch
                {
                    UnityWebRequest.Result.Success => FormatModelStatus(request.downloadHandler.text),
                    UnityWebRequest.Result.ConnectionError => "AI: server offline",
                    _ when request.responseCode == 503 => "AI: loading model…",
                    _ => "AI: model status unavailable"
                };
            }

            yield return refreshDelay;
        }
    }

    private static string FormatModelStatus(string json)
    {
        ServerProperties properties;
        try
        {
            properties = JsonUtility.FromJson<ServerProperties>(json);
        }
        catch (ArgumentException)
        {
            return "AI: model status unavailable";
        }

        if (string.IsNullOrEmpty(properties?.model_path))
            return "AI: model unknown";

        string model = Path.GetFileNameWithoutExtension(properties.model_path.Replace('\\', '/'));
        if (properties.is_sleeping)
            return $"AI: {model} (sleeping)";

        int contextSize = properties.default_generation_settings?.n_ctx ?? 0;
        return contextSize > 0 ? $"AI: {model} · ctx {contextSize}" : $"AI: {model}";
    }

    private void Update()
    {
        if (_latestRequest == null || !_latestRequest.IsRunning || !_responseTime)
            return;

        long tenths = _latestRequest.ElapsedMilliseconds / 100;
        if (tenths == _displayedTenths)
            return;

        _displayedTenths = tenths;
        _responseTime.text = $"AI thinking  {tenths / 10.0:F1} s";
    }

    public void SendAIMessage()
    {
        _ = SendAIMessageAsync();
    }

    private async Task SendAIMessageAsync()
    {
        var request = Stopwatch.StartNew();
        _latestRequest = request;
        _displayedTenths = 0;
        if (_responseTime)
            _responseTime.text = "AI thinking  0.0 s";

        bool answered = false;
        try
        {
            await AIToolsStarter.AIStarter.Chat(_message.text);
            answered = true;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            request.Stop();
            if (_latestRequest == request && _responseTime)
            {
                string status = answered ? "AI response" : "AI error";
                _responseTime.text = $"{status}  {request.Elapsed.TotalSeconds:F2} s";
            }
        }
    }
}
