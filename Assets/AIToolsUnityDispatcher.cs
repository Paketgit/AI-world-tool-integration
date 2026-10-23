using System;
using System.Threading;
using UnityEngine;

public class AIToolsUnityDispatcher : MonoBehaviour, IAIToolsDispacther
{
    private SynchronizationContext _main;

    void Start()   // Start гарантированно на main thread, в отличие от Awake при загрузке сцены
    {
        _main = SynchronizationContext.Current;
        if (_main == null)
            Debug.LogError("[Dispatcher] SynchronizationContext.Current == null");
    }

    public void CreateBoxAt(float x, float y, float z)
    {
        if (SynchronizationContext.Current == _main)
        {
            CreateBoxInternal(x, y, z);
            return;
        }

        Exception error = null;
        _main.Send(_ =>
        {
            try { CreateBoxInternal(x, y, z); }
            catch (Exception e) { error = e; }
        }, null);

        if (error != null) throw error;
    }

    private void CreateBoxInternal(float x, float y, float z)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "IM A FUCKING BOX CREATE BY AI";
        go.transform.position = new Vector3(x, y, z);
        Debug.Log("Box created " + go.name);
    }
}