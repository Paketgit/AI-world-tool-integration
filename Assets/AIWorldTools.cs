using UnityEngine;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.ComponentModel;
using System.Threading;

public class AIWorldTools
{
    public AIWorldTools()
    {
        Debug.Log("AIWorldTools has created");
    }


    [KernelFunction, Description("Создаёт коробку на координатах X Y Z, на вход X Y Z")]
    public void CreateBoxAt(float x, float y, float z)
    {
        AIToolsStarter.Instance.AIToolsDispacther.CreateBoxAt(x, y, z);
    }

    // [KernelFunction, Description("Ставит игровой объект на координаты X Y Z, на вход GameObject X Y Z")]
    // public void SetToGameObjNewPos(GameObject obj, float x, float y, float z)
    // {
    //     obj.transform.position = new Vector3(x, y ,z);
    // }

}
