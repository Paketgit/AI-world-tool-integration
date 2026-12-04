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
    
    [KernelFunction]
    [Description(
        "Устанавливает тип чанка, когда известны точные координаты X и Z. " +
        "Допустимые типы указаны в карте. Empty задаёт тип пустого участка. Возвращает true, если чанк имеет заданный тип."
    )]
    public bool SetChunkType(
        [Description("Координата чанка по оси X, начиная с 0.")] int x,
        [Description("Координата чанка по оси Z, начиная с 0.")] int z,
        [Description("Тип чанка")] string chunkType)
    {
        return AIToolsStarter.Instance
            .AIToolsDispacther.SetChunkType(x, z, chunkType);
    }

    [KernelFunction]
    [Description(
        "Размещает зарегистрированный объект в конкретном Place чанка по его уникальному ID. " +
        "Используй только существующие PlaceId и ObjectId."
    )]
    public bool PlaceObject(
        [Description("Точный ID свободного Place из актуальной карты.")] string placeId,
        [Description("Точный ID объекта из реестра.")] string objectId)
    {
        return AIToolsStarter.Instance
            .AIToolsDispacther.PlaceObject(
                placeId,
                objectId
            );
    }

    [KernelFunction, Description(
        "Размещает объект в свободном Place указанного чанка. Используй после создания чанка или для размещения по его координатам. Возвращает true при размещении.")]
    public bool PlaceObjectInChunk(
        [Description("Координата чанка по оси X.")] int x,
        [Description("Координата чанка по оси Z.")] int z,
        [Description("Точный ID объекта из реестра.")] string objectId)
    {
        return AIToolsStarter.Instance.AIToolsDispacther.PlaceObjectInChunk(x, z, objectId);
    }

    [KernelFunction, Description("Отвечает игроку на вопрос, даёт идею или описывает замысел. Изменения подтверждает Unity.")]
    public string Answer(
        [Description("Короткий ответ или замысел на языке игрока.")] string text)
    {
        return text;
    }


    // временно отключен
    // [KernelFunction, Description(
    // "Создаёт НОВУЮ коробку в координатах X Y Z с именем. " +
    // "Используй ТОЛЬКО когда пользователь просит создать новый объект. " +
    // "НЕ используй для перемещения уже существующих объектов. " +
    // "Возвращает имя созданного объекта.")]    
    // public string CreateBoxAt(float x, float y, float z, string name)
    // {
    //     return AIToolsStarter.Instance.AIToolsDispacther.CreateBoxAt(x, y, z, name);
    // }

    // [KernelFunction, Description(
    // "Перемещает УЖЕ СУЩЕСТВУЮЩИЙ объект с именем objName в координаты X Y Z. " +
    // "Используй, когда пользователь просит передвинуть/переместить/поставить объект. " +
    // "Возвращает true при успехе, false при ошибке.")]
    // public bool SetObjNewPosByName(String objName, float x, float y, float z)
    // {
    //     return AIToolsStarter.Instance.AIToolsDispacther.SetObjNewPosByName(objName, x, y, z);
    // }

    [KernelFunction, Description(
    "Читает реестр объектов с точными ID. Начальный реестр уже передан в контексте.")]
    public string GetAllRegistredObject()
    {
        return AIToolsStarter.Instance.AIToolsDispacther.GetAllRegistredObject();
    }

    [KernelFunction, Description(
    "Читает текущую карту: размер, типы доступных чанков, координаты, места для объектов и их занятость. Используй для выбора конкретных мест и проверки состояния мира.")]
    public string GetTreeOfChunks()
    {
        return AIToolsStarter.Instance.AIToolsDispacther.GetTreeOfChunks();
    }

    public bool PlaceObjectToPlaceByID(string PlaceID, string registredObject)
    {
        return AIToolsStarter.Instance.AIToolsDispacther.PlaceObjectToPlaceByID(PlaceID, registredObject);
    }
}
