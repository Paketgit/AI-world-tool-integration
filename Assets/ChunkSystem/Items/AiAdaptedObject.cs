using UnityEngine;

[CreateAssetMenu(
    fileName = "AIAdaptedObject",
    menuName = "AI/AIAdaptedObject",
    order = 0
)]
public class AIAdaptedObject : ScriptableObject
{
    [SerializeField, InspectorName("Object ID")]
    string _objectId;

    [SerializeField, InspectorName("Description")]
    string _description;

    [SerializeField, InspectorName("Prefab")]
    GameObject _prefab;

    public string ObjectId => _objectId;
    public string Description => _description;
    public GameObject Prefab => _prefab;
}