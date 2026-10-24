using System;
using System.Threading;
using UnityEngine;

public class AIToolsUnityDispatcher : MonoBehaviour, IAITools
{
    private SynchronizationContext _main;

    void Start()   // Start гарантированно на main thread, в отличие от Awake при загрузке сцены
    {
        _main = SynchronizationContext.Current;
        if (_main == null)
            Debug.LogError("[Dispatcher] SynchronizationContext.Current == null");
    }

    public string CreateBoxAt(float x, float y, float z, string name)
    {
        string tmp = "";
        Exception error = null;
        _main.Send(_ =>
        {
            try { 
                Debug.Log("I perform CreateBoxAt in _main.Send (delegate)");
                tmp = CreateBoxInternal(x, y, z, name); 
                }
            catch (Exception e) { 
                Debug.Log(e);    
                error = e; 
            }        
        }, null);

        if (error != null) throw error;

        return tmp;
    }

    private string CreateBoxInternal(float x, float y, float z, string name="IM A FUCKING BOX CREATE BY AI")
    {
        var gameObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gameObj.name = name;
        gameObj.transform.position = new Vector3(x, y, z);
        Debug.Log("Box created " + gameObj.name + " ID: " + gameObj.GetInstanceID());

        return gameObj.name;
    }

    public bool SetObjNewPosByName(String objName, float x, float y, float z)
    {
        Exception error = null;
        _main.Send(_ =>
        {
            try { SetObjNewPosByNameInternal(objName, x, y, z); }
            catch (Exception e) { 
                Debug.Log("ObjID " + objName + e);    
                error = e; 
            }
        }, null);

        if (error != null) return false;    

        return true;
    }

    public void SetObjNewPosByNameInternal(String objName, float x, float y, float z)
    {
        GameObject.Find(objName).transform.position = new Vector3(x, y, z);
    }

}