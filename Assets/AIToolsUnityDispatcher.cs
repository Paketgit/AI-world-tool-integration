using System;
using System.Linq;
using System.Threading;
using UnityEngine;

public class AIToolsUnityDispatcher : MonoBehaviour, IAITools
{
    private SynchronizationContext _main;
    [SerializeField] ChunksManager _chunksManager;
    [SerializeField] AIAdaptedObjectsRegister _objectsRegister;

    void Start()   // Start гарантированно на main thread, в отличие от Awake при загрузке сцены
    {
        _main = SynchronizationContext.Current;
        if (_main == null)
            Debug.LogError("[Dispatcher] SynchronizationContext.Current == null");
    }
    public bool SetChunkType(int x, int z, string type)
    {
        bool result = false;

        _main.Send(_ =>
        {
            if (TryParseNamedValue(type, out ChunkTypes chunkType))
            {
                result = _chunksManager.SetChunkType(
                    new Vector2Int(x, z),
                    chunkType
                );
            }
        }, null);

        return result;
    }

    private static bool TryParseNamedValue<T>(string value, out T parsed) where T : struct, Enum
    {
        return Enum.TryParse(value, true, out parsed) &&
               string.Equals(Enum.GetName(typeof(T), parsed), value.Trim(), StringComparison.OrdinalIgnoreCase);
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

    public String GetAllRegistredObject()
    {
        String tmp = "";
        _main.Send(_ =>
        {
            try
            {
                tmp = _objectsRegister.GetAllRegistredObjectsString();
            }
            catch (Exception e) { 
                Debug.Log(e);    
            } 
        }, null);

        return tmp;
    }

    public string GetTreeOfChunks()
    {
                String tmp = "";
        _main.Send(_ =>
        {
            try
            {
                tmp = _chunksManager.GetTreeOfChunks();
            }
            catch (Exception e) { 
                Debug.Log(e);    
            } 
        }, null);

        return tmp;
    }



    public bool PlaceObject(
        string placeId,
        string objectId)
    {
        bool result = false;

        _main.Send(_ =>
        {
            result = PlaceObject(_chunksManager.GetPlaceByID(placeId), objectId);
        }, null);

        return result;
    }

    public bool PlaceObjectInChunk(int x, int z, string objectId)
    {
        bool result = false;
        _main.Send(_ =>
        {
            var chunk = _chunksManager.GetChunk(new Vector2Int(x, z));
            Place place = chunk?.getChunkPlaces().FirstOrDefault(candidate =>
                candidate != null && candidate.isActiveAndEnabled && !candidate.IsOccupied);
            result = PlaceObject(place, objectId);
        }, null);

        return result;
    }

    private bool PlaceObject(Place place, string objectId)
    {
        if (place == null || string.IsNullOrWhiteSpace(objectId))
            return false;

        var aiObject = _objectsRegister.GetObjectById(objectId);
        return aiObject != null && place.PlaceObject(aiObject.Prefab);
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

    public bool PlaceObjectToPlaceByID(string PlaceID, string registredObject)
    {
        bool result = false;
        Exception error = null;
        _main.Send(_ =>
        {
            try
            {
                result = _chunksManager.GetPlaceByID(PlaceID).PlaceObject(_objectsRegister.GetObjectById(registredObject).Prefab);
            }
            catch (Exception e) { 
                error = e; 
            }
        }, null);

        if (error != null) return false;    

        return result;
    }
}
