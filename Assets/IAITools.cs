using System;

public interface IAITools
{
    bool SetChunkType(
        int x, 
        int z, 
        string type
    );
    // string SetChunkTypeByLocation(string type, string location, string nearType = "");
    bool PlaceObject(
        string placeId,
        string objectId
    );
    bool PlaceObjectInChunk(int x, int z, string objectId);
    // public string CreateBoxAt(float x, float y, float z, string name);
    // public bool SetObjNewPosByName(string objName, float x, float y, float z);
    public string GetAllRegistredObject();
    public string GetTreeOfChunks();
    public bool PlaceObjectToPlaceByID(string PlaceID, string registredObject);
}
