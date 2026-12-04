using System.Collections.Generic;

public interface IChunk
{
    string getChunkName();
    IReadOnlyList<Place> getChunkPlaces();
    void Init(ChunksManager chunksManager);
}