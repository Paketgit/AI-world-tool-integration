using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public sealed class AIWorldToolsWindow : EditorWindow
{
    private static readonly MethodInfo[] Tools = typeof(AIWorldTools)
        .GetInterfaceMap(typeof(IAITools)).TargetMethods
        .OrderBy(method => method.Name, StringComparer.Ordinal)
        .ToArray();

    private static readonly string[] ToolNames = Tools.Select(method => method.Name).ToArray();

    private AIWorldTools _worldTools;
    private object[][] _arguments;
    private int _selectedTool;
    private Vector2 _scrollPosition;
    private string _result;
    private bool _failed;

    [MenuItem("Tools/AI Debug/World Tools")]
    private static void Open()
    {
        GetWindow<AIWorldToolsWindow>("AI World Tools");
    }

    private void OnEnable()
    {
        _arguments = Tools.Select(method => method.GetParameters().Select(DefaultValue).ToArray()).ToArray();
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            _result = null;

        Repaint();
    }

    private void OnGUI()
    {
        if (Tools.Length == 0)
        {
            EditorGUILayout.HelpBox("В IAITools нет доступных методов.", MessageType.Info);
            return;
        }

        _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
        _selectedTool = Mathf.Clamp(_selectedTool, 0, Tools.Length - 1);
        _selectedTool = EditorGUILayout.Popup("Функция", _selectedTool, ToolNames);
        MethodInfo method = Tools[_selectedTool];
        object[] arguments = _arguments[_selectedTool];
        string description = method.GetCustomAttribute<DescriptionAttribute>()?.Description;
        if (!string.IsNullOrEmpty(description))
            EditorGUILayout.HelpBox(description, MessageType.None);

        bool supported = true;
        ParameterInfo[] parameters = method.GetParameters();
        for (int i = 0; i < parameters.Length; i++)
            supported &= DrawParameter(parameters[i], ref arguments[i]);

        AIToolsStarter starter = AIToolsStarter.Instance;
        bool playing = EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode;
        bool ready = playing && starter &&
                     starter.AIToolsDispacther is AIToolsUnityDispatcher dispatcher &&
                     dispatcher && dispatcher.isActiveAndEnabled;

        if (!playing)
            EditorGUILayout.HelpBox("Включите Play Mode для вызова функций.", MessageType.Info);
        else if (!ready)
            EditorGUILayout.HelpBox("В сцене нужен AIToolsStarter со ссылкой на активный AIToolsUnityDispatcher.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(!ready || !supported))
        {
            if (GUILayout.Button("Вызвать"))
                InvokeTool(method, arguments);
        }

        if (_result != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(_failed ? "Ошибка вызова" : "Результат", EditorStyles.boldLabel);
            var style = EditorStyles.wordWrappedLabel;
            float height = style.CalcHeight(new GUIContent(_result), Mathf.Max(1f, position.width - 24f));
            EditorGUILayout.SelectableLabel(_result, style, GUILayout.Height(height + 8f));
        }

        EditorGUILayout.EndScrollView();
    }

    private static object DefaultValue(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
            return parameter.DefaultValue;

        Type type = parameter.ParameterType;
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    private static bool DrawParameter(ParameterInfo parameter, ref object value)
    {
        var label = new GUIContent(parameter.Name, parameter.GetCustomAttribute<DescriptionAttribute>()?.Description);
        if (parameter.ParameterType == typeof(int))
            value = EditorGUILayout.IntField(label, (int)value);
        else if (parameter.ParameterType == typeof(float))
            value = EditorGUILayout.FloatField(label, (float)value);
        else if (parameter.ParameterType == typeof(string))
            value = EditorGUILayout.TextField(label, (string)value ?? string.Empty);
        else
        {
            EditorGUILayout.HelpBox($"Поле {parameter.Name} имеет неподдерживаемый тип {parameter.ParameterType.Name}.", MessageType.Warning);
            return false;
        }

        return true;
    }

    private void InvokeTool(MethodInfo method, object[] arguments)
    {
        try
        {
            _worldTools ??= new AIWorldTools();
            object result = method.Invoke(_worldTools, arguments);
            _result = $"{method.Name}\n{result ?? "null"}";
            _failed = false;
        }
        catch (TargetInvocationException error) when (error.InnerException != null)
        {
            ShowError(method, error.InnerException);
        }
        catch (Exception error)
        {
            ShowError(method, error);
        }
    }

    private void ShowError(MethodInfo method, Exception error)
    {
        _result = $"{method.Name}\n{error.GetType().Name}\n{error.Message}";
        _failed = true;
    }
}
