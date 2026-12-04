using UnityEngine;

public class Place : MonoBehaviour, IPlace
{
    [SerializeField]
    string _placeId;

    [SerializeField]
    string _description;

    [SerializeField]
    bool _isOccupied;

    GameObject _placedObject;
    ChunksManager _chunksManager;

    public string ID => _placeId;
    public string Description => _description;
    public bool IsOccupied => _isOccupied;

    public void Init(ChunksManager chunksManager)
    {
        _chunksManager = chunksManager;
        Place registered = _chunksManager.GetPlaceByID(_placeId);
        if (registered == this)
            return;

        if (string.IsNullOrWhiteSpace(_placeId) || registered != null)
            _placeId = ExtensionsFuncs.GenerateUniqueID();

        _chunksManager.RegisterPlace(this);
    }

    void OnDestroy()
    {
        _chunksManager?.UnRegisterPlace(this);
    }

    public Transform getPlaceTransform()
    {
        return transform;
    }

    public bool PlaceObject(GameObject prefab)
    {
        if (_isOccupied || !isActiveAndEnabled || prefab == null)
            return false;

        _placedObject = Instantiate(
            prefab,
            transform.position,
            transform.rotation,
            transform
        );

        _isOccupied = true;
        return true;
    }

    public void ClearPlace()
    {
        if (_placedObject != null)
            Destroy(_placedObject);

        _placedObject = null;
        _isOccupied = false;
    }


}
