using UnityEngine;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.ComponentModel;
using System.Threading;
using System;

public class AIWorldTools : IAITools
{
    public AIWorldTools()
    {
        Debug.Log("AIWorldTools has created");
    }


    [KernelFunction, Description(
    "Создаёт НОВУЮ коробку в координатах X Y Z с именем. " +
    "Используй ТОЛЬКО когда пользователь просит создать новый объект. " +
    "НЕ используй для перемещения уже существующих объектов. " +
    "Возвращает имя созданного объекта.")]    
    public string CreateBoxAt(float x, float y, float z, string name)
    {
        return AIToolsStarter.Instance.AIToolsDispacther.CreateBoxAt(x, y, z, name);
    }

[KernelFunction, Description(
    "Перемещает УЖЕ СУЩЕСТВУЮЩИЙ объект с именем objName в координаты X Y Z. " +
    "Используй, когда пользователь просит передвинуть/переместить/поставить объект. " +
    "Возвращает true при успехе, false при ошибке.")]
    public bool SetObjNewPosByName(String objName, float x, float y, float z)
    {
        return AIToolsStarter.Instance.AIToolsDispacther.SetObjNewPosByName(objName, x, y, z);
    }

}
