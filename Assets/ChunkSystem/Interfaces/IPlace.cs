using UnityEngine;

public interface IPlace {
    public Transform getPlaceTransform();
    void Init(ChunksManager chunksManager);
}