using UnityEngine;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;

[RequireComponent(typeof(AIToolsUnityDispatcher))]
public class AIToolsStarter : MonoBehaviour {
    public static AIToolsStarter Instance { get; private set; }

    public static AIStarter AIStarter { get; private set;}
    [SerializeField] AIToolsUnityDispatcher _AIToolsDispacther;
    public IAIToolsDispacther AIToolsDispacther => _AIToolsDispacther;

    void Awake()
    {
        Debug.Log(typeof(Kernel).Assembly.GetName().Version);

        Instance = this;

        AIStarter = new AIStarter();
    }
}