using UnityEngine;
using System.Collections.Generic;
using System;
using System.Text;

[CreateAssetMenu(
    fileName = "AIAdaptedObjectsRegister",
    menuName = "AI/Objects Register",
    order = 0
)]
public class AIAdaptedObjectsRegister : ScriptableObject
{
    [SerializeField]
    List<AIAdaptedObject> _objects = new();

    public IReadOnlyList<AIAdaptedObject> Objects => _objects;

    public AIAdaptedObject GetObjectById(string objectId)
    {
        return _objects.Find(x => x != null && x.ObjectId == objectId);
    }

    public String GetAllRegistredObjectsString()
    {
        var catalog = new StringBuilder();

        foreach (var obj in _objects)
        {
            if (obj == null || obj.Prefab == null)
                continue;

            catalog.AppendLine($"{obj.ObjectId}: {obj.Description}");
        }
        return catalog.ToString();
    }
}
