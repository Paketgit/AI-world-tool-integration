using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class ChunksManager : MonoBehaviour
{
    [Header("Chunk Settings")]
    [SerializeField] float _chunkSize = 5f;
    [SerializeField] int _countLength = 7;
    [SerializeField] int _countWidth = 7;

    [Header("Chunk Prefabs")]
    [SerializeField] List<Chunk> _chunkPrefabs = new();

    readonly Dictionary<Vector2Int, Chunk> _registeredChunks = new();
    readonly Dictionary<ChunkTypes, Chunk> _chunkTemplates = new();
    Vector2Int _gridSize;
    Dictionary<String, Place> _placeRegister = new();

    static readonly Vector2Int[] Neighbors =
    {
        Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up
    };

    public enum ChunkLocation { Anywhere, Center, Edge, Corner, Near }

    public float ChunkSize => _chunkSize;

    private void Awake()
    {
        RegisterChunkTemplates();
        GenerateChunks(_countLength, _countWidth);
    }

    private void OnEnable()
    {
        AIStarter.AIGetAnswer += CheckEmptyChunkAvailable;
    }

    private void OnDisable()
    {
        AIStarter.AIGetAnswer -= CheckEmptyChunkAvailable;
    }

    private void CheckEmptyChunkAvailable(List<Vector2Int> emptyChunks)
    {
        foreach (Vector2Int coordinate in _registeredChunks.Keys)
        {
            if (IsFreeChunk(coordinate))
                emptyChunks.Add(coordinate);
        }
    }

    public void RegisterPlace(Place place)
    {
        _placeRegister.Add(place.ID, place);
    }

    public void UnRegisterPlace(Place place)
    {
        if (GetPlaceByID(place.ID) == place)
            _placeRegister.Remove(place.ID);
    }
    
    public Place GetPlaceByID(string ID)
    {
        return ID != null && _placeRegister.TryGetValue(ID, out Place place) ? place : null;
    }

    private void RegisterChunkTemplates()
    {
        foreach (var chunk in _chunkPrefabs)
        {
            if (chunk == null)
                throw new Exception("Chunk in chunk prefabs is empty");

            _chunkTemplates[chunk.Type] = chunk;
        }
    }

    public void GenerateChunks(int countLength, int countWidth)
    {
        Chunk template = GetChunkTemplate(ChunkTypes.Empty);
        if (template == null)
            return;

        foreach (Chunk chunk in _registeredChunks.Values)
        {
            if (chunk == null)
                continue;

            DestroyChunk(chunk);
        }

        _registeredChunks.Clear();
        _gridSize = new Vector2Int(countLength, countWidth);

        for (int x = 0; x < countLength; x++)
        {
            for (int z = 0; z < countWidth; z++)
            {
                Vector3 position = new Vector3(x * _chunkSize, 0, z * _chunkSize);
                Chunk chunk = Instantiate(template, position, Quaternion.identity, transform);
                chunk.name = $"Chunk_{x}_{z}";
                chunk.Init(this);
                _registeredChunks.Add(new Vector2Int(x, z), chunk);
            }
        }
    }

    private Chunk GetChunkTemplate(ChunkTypes type)
    {
        if (_chunkTemplates.TryGetValue(type, out var chunk))
            return chunk;

        Debug.LogError($"Chunk template {type} not found!");
        return null;
    }

    public IChunk GetChunk(Vector2Int coordinate)
    {
        _registeredChunks.TryGetValue(coordinate, out var chunk);
        return chunk;
    }

    public bool IsChunkExists(Vector2Int coordinate)
    {
        return _registeredChunks.ContainsKey(coordinate);
    }

    public bool SetChunkType(Vector2Int coordinate, ChunkTypes type)
    {
        if (!_registeredChunks.TryGetValue(coordinate, out Chunk oldChunk) || oldChunk == null)
            return false;

        if (oldChunk.Type == type)
            return true;

        Chunk template = GetChunkTemplate(type);
        if (template == null)
            return false;

        ReplaceChunk(coordinate, InstantiateChunkAt(coordinate, template));
        return true;
    }

    private Chunk InstantiateChunkAt(Vector2Int coordinate, Chunk template)
    {
        Transform current = _registeredChunks[coordinate].transform;
        return Instantiate(template, current.position, current.rotation, transform);
    }

    private void ReplaceChunk(Vector2Int coordinate, Chunk newChunk)
    {
        Chunk oldChunk = _registeredChunks[coordinate];
        DestroyChunk(oldChunk);
        newChunk.name = $"Chunk_{coordinate.x}_{coordinate.y}";
        newChunk.Init(this);
        _registeredChunks[coordinate] = newChunk;
    }

    private void DestroyChunk(Chunk chunk)
    {
        foreach (Place place in chunk.getChunkPlaces())
        {
            if (place != null)
                UnRegisterPlace(place);
        }

        chunk.gameObject.SetActive(false);
        Destroy(chunk.gameObject);
    }

    private bool HasChunkType(ChunkTypes type) => _registeredChunks.Values.Any(chunk => chunk != null && chunk.Type == type);

    private bool IsFreeChunk(Vector2Int coordinate) =>
        _registeredChunks.TryGetValue(coordinate, out Chunk chunk) && chunk != null &&
        chunk.Type == ChunkTypes.Empty && !chunk.HasOccupiedPlaces;

    public string SetChunkTypeByLocation(ChunkTypes type, ChunkLocation location, ChunkTypes? nearType)
    {
        if (!_chunkTemplates.ContainsKey(type))
            return $"Failed: no prefab registered for {type}.";

        if (type == ChunkTypes.Empty)
            return "Failed: give exact coordinates to clear a chunk.";

        if (location == ChunkLocation.Near)
        {
            if (!nearType.HasValue)
                return "Failed: specify nearType for the near location.";

            if (!HasChunkType(nearType.Value))
                return $"Failed: there is no {nearType.Value} on the map.";
        }

        for (int x = 0; x < _gridSize.x; x++)
        {
            for (int z = 0; z < _gridSize.y; z++)
            {
                var coordinate = new Vector2Int(x, z);
                if (!IsFreeChunk(coordinate) || !MatchesLocation(coordinate, location, nearType))
                    continue;

                if (SetChunkType(coordinate, type))
                    return $"Success: placed {type} at (x={x}, z={z}).";
            }
        }

        return $"Failed: no free Empty chunk matches {location}.";
    }

    private bool MatchesLocation(Vector2Int coordinate, ChunkLocation location, ChunkTypes? nearType)
    {
        bool xBorder = coordinate.x == 0 || coordinate.x == _gridSize.x - 1;
        bool zBorder = coordinate.y == 0 || coordinate.y == _gridSize.y - 1;

        return location switch
        {
            ChunkLocation.Anywhere => true,
            ChunkLocation.Center => Mathf.Abs(2 * coordinate.x - (_gridSize.x - 1)) <= 1 &&
                                    Mathf.Abs(2 * coordinate.y - (_gridSize.y - 1)) <= 1,
            ChunkLocation.Edge => xBorder || zBorder,
            ChunkLocation.Corner => xBorder && zBorder,
            ChunkLocation.Near => Neighbors.Any(offset =>
                _registeredChunks.TryGetValue(coordinate + offset, out Chunk neighbor) &&
                neighbor != null && neighbor.Type == nearType),
            _ => false
        };
    }

    public string GetTreeOfChunks()
    {
        var tree = new StringBuilder();
        tree.AppendLine($"Map: {_gridSize.x} by {_gridSize.y}. Coordinates: (x, z), starting at 0.");
        tree.AppendLine($"Available chunk types: {string.Join(", ", _chunkTemplates.Keys.OrderBy(type => type))}.");

        foreach (var pair in _registeredChunks.OrderBy(pair => pair.Key.x).ThenBy(pair => pair.Key.y))
        {
            Vector2Int coordinate = pair.Key;
            Chunk chunk = pair.Value;
            if (chunk == null)
                continue;

            tree.AppendLine($"Chunk ({coordinate.x}, {coordinate.y}), |Chunk type: {chunk.Type}|");
            foreach (Place place in chunk.getChunkPlaces())
            {
                if (place == null)
                    continue;

                string status = place.IsOccupied ? "occupied" : "free";
                tree.AppendLine($"- {place.ID} ({status}) {place.Description}".TrimEnd());
            }
        }

        return tree.ToString();
    }
}
