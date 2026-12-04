using UnityEngine;
using System.Collections.Generic;

public class Chunk : MonoBehaviour, IChunk
{
    [SerializeField]
    ChunkTypes _chunkType;

    [SerializeField]
    List<Place> _places = new();

    ChunksManager _chunksManager;
    
    public void Init(ChunksManager chunksManager)
    {
        _chunksManager = chunksManager;
        foreach(Place place in _places)
        {
            if (place != null)
                place.Init(chunksManager);
        }
    }

    public ChunkTypes Type => _chunkType;

    public bool HasOccupiedPlaces => _places.Exists(place => place != null && place.IsOccupied);


    public string getChunkName()
    {
        return gameObject.name;
    }

    public IReadOnlyList<Place> getChunkPlaces()
    {
        return _places;
    }

    public Place GetPlaceById(string placeId)
    {
        return _places.Find(x => x.ID == placeId);
    }
}
