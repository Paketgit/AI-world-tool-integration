using System;

public interface IAITools
{
    public string CreateBoxAt(float x, float y, float z, string name);
    public bool SetObjNewPosByName(String objName, float x, float y, float z);

}