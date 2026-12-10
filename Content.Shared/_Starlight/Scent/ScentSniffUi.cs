using Robust.Shared.Serialization;

namespace Content.Shared._Starlight.Scent;

[Serializable, NetSerializable]
public enum ScentSniffUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public enum ScentFreshness : byte
{
    VeryFresh,
    Fresh,
    SomewhatFresh,
    NotVeryFresh,
}

[Serializable, NetSerializable]
public sealed class ScentTraceEntry
{
    public readonly string ScentId;
    public readonly ScentFreshness Freshness;
    public readonly string Species;

    public ScentTraceEntry(string scentId, ScentFreshness freshness, string species)
    {
        ScentId = scentId;
        Freshness = freshness;
        Species = species;
    }
}

[Serializable, NetSerializable]
public sealed class ScentSniffBoundUserInterfaceState : BoundUserInterfaceState
{
    public readonly List<ScentTraceEntry> Entries;
    public readonly string? OwnScentId;

    public ScentSniffBoundUserInterfaceState(List<ScentTraceEntry> entries, string? ownScentId)
    {
        Entries = entries;
        OwnScentId = ownScentId;
    }
}

[Serializable, NetSerializable]
public sealed class ScentSniffTrackMessage : BoundUserInterfaceMessage
{
    public readonly string ScentId;

    public ScentSniffTrackMessage(string scentId)
    {
        ScentId = scentId;
    }
}
