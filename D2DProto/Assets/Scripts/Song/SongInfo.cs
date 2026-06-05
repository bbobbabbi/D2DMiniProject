// Data needed to run one song in the prototype.
public sealed class SongInfo
{
    public readonly string Id;
    public readonly string Title;
    public readonly string ResourceName;
    public readonly string AssetPath;
    // Used by BeatPrototypeController.BeatSec.
    // Each SongInfo can have its own BPM.
    public readonly float Bpm;
    // Adjusts where beat 0 starts inside the audio clip.
    public readonly float Offset;
    // Per-song gameplay tuning copied into BeatPrototypeController at game start.
    public readonly float SpawnEvery;
    public readonly int[] TravelBeats;
    public readonly float MovePart;
    public readonly float MovePower;

    public SongInfo(
        string id,
        string title,
        string resourceName,
        string assetPath,
        float bpm,
        float offset,
        float spawnEvery,
        int[] travelBeats,
        float movePart,
        float movePower)
    {
        Id = id;
        Title = title;
        ResourceName = resourceName;
        AssetPath = assetPath;
        Bpm = bpm;
        Offset = offset;
        SpawnEvery = spawnEvery;
        TravelBeats = travelBeats;
        MovePart = movePart;
        MovePower = movePower;
    }
}
