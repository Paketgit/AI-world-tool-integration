using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class MainUIManager : MonoBehaviour {
    [SerializeField] TextMeshProUGUI _message;

    public void SendAIMessage()
    {
        _ = SendAIMessageAsync();
    }

    private async Task SendAIMessageAsync()
    {
        try
        {
            await AIToolsStarter.AIStarter.Chat(_message.text);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }  
}