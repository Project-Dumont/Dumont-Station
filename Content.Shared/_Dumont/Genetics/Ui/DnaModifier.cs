using Content.Shared.Chemistry;
using Robust.Shared.Serialization;

namespace Content.Shared.Genetics.UI;

public sealed class SharedDnaModifier
{
    public const string OccupantSlotName = "scanner-bodyContainer";
    public const string DiskSlotName = "diskSlot";
    public const string InputSlotName = "beakerSlot";
    public const string SolutionSlotName = "beaker";
}

[Serializable, NetSerializable]
public sealed class GeneCatalogEntry
{
    public string GeneId { get; set; } = string.Empty;
    public string GeneName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public bool Discovered { get; set; }
    public bool Active { get; set; }
    public bool Available { get; set; }
}

[Serializable, NetSerializable]
public sealed class HealthBarSegment
{
    /// <summary>Damage type prototype ID, used by the client for the name and color.</summary>
    public string DamageType { get; set; } = string.Empty;

    /// <summary>Share of the subject's maximum health occupied by this damage type (0 to 1).</summary>
    public float Fraction { get; set; }
}

[Serializable, NetSerializable]
public sealed class DnaModifierBoundUserInterfaceState : BoundUserInterfaceState
{
    public List<GeneticGeneState> Genes = new();
    public GeneticPuzzleState? Puzzle;
    public List<string> AppearanceFields = new();
    // All EU fields the scanned species can actually use. The transfer menu
    // uses it to hide impossible choices (e.g. hair on a reptilian).
    public List<string> SupportedAppearanceFields = new();
    public Dictionary<string, List<string>> AppearanceOptions = new();
    // Currently applied marking id per style field, so the UI can preselect
    // the marking stored in the DNA instead of defaulting to "none".
    public Dictionary<string, string> AppearanceSelections = new();
    // Maximum stackable layers per layered marking group (keyed by the
    // color group, e.g. "BodyMarkingColor"), taken from the species'
    // marking point budget.
    public Dictionary<string, int> AppearanceMarkingSlots = new();
    public string GeneticStatus = string.Empty;
    // Score of genetic instability shown in the window header, above the tabs.
    public int SubjectInstability;
    // Status shown inside the Combine tab (e.g. which block received the
    // newly activated gene). Kept separate so sequencing messages do not
    // leak into the combine layout and vice versa.
    public string CombineStatus = string.Empty;
    // True while the 10 second combination reaction is running. The tab shows
    // a progress bar and disables the controls until the server resolves it.
    public bool CombineInProgress;
    // 0 to 1 progress of the current combination, and the seconds left.
    public float CombineProgress;
    public float CombineRemaining;
    public readonly NetEntity Console;
    public readonly NetEntity? ScannerBody;
    public readonly UniqueIdentifiersData? Unique;
    public readonly List<EnzymesPrototypeInfo>? Enzymes;
    public readonly EnzymeInfo? Enzyme;
    public readonly string? ScannerBodyInfo;
    public readonly string? ScannerBodyStatus;
    public readonly string? ScannerBodyDna;
    public readonly string? ScannerSpecies;
    public readonly float ScannerBodyHealth;
    public readonly List<HealthBarSegment> ScannerBodyDamage;
    public readonly bool ScannerHasBeaker;
    public readonly ContainerInfo? InputContainerInfo;
    public readonly bool ScannerInRange;
    public readonly bool HasDisk;
    public readonly Dictionary<int, EnzymeInfo?> Buffers;
    public readonly List<GeneCatalogEntry>? GeneCatalog;
    public readonly TimeSpan InjectorCooldownRemaining;
    public readonly TimeSpan SubjectInjectCooldownRemaining;
    public readonly bool Portable;
    public DnaModifierBoundUserInterfaceState(
        NetEntity console,
        UniqueIdentifiersData?
        unique,
        List<EnzymesPrototypeInfo>?
        enzymes,
        EnzymeInfo? enzyme,
        string? scannerBodyInfo,
        string? scannerBodyStatus,
        string? scannerBodyDna,
        string? scannerSpecies,
        float scannerBodyHealth,
        List<HealthBarSegment> scannerBodyDamage,
        bool scannerHasBeaker,
        ContainerInfo? inputContainerInfo,
        bool scannerInRange,
        bool hasDisk,
        Dictionary<int, EnzymeInfo?> buffers,
        List<GeneCatalogEntry>? geneCatalog,
        TimeSpan injectorCooldownRemaining,
        TimeSpan subjectInjectCooldownRemaining,
        NetEntity? scannerBody = null,
        bool portable = false)
    {
        Console = console;
        ScannerBody = scannerBody;
        Unique = unique;
        Enzymes = enzymes;
        Enzyme = enzyme;
        ScannerBodyInfo = scannerBodyInfo;
        ScannerBodyStatus = scannerBodyStatus;
        ScannerBodyDna = scannerBodyDna;
        ScannerSpecies = scannerSpecies;
        ScannerBodyHealth = scannerBodyHealth;
        ScannerBodyDamage = scannerBodyDamage;
        ScannerHasBeaker = scannerHasBeaker;
        InputContainerInfo = inputContainerInfo;
        ScannerInRange = scannerInRange;
        HasDisk = hasDisk;
        Buffers = buffers;
        GeneCatalog = geneCatalog;
        InjectorCooldownRemaining = injectorCooldownRemaining;
        SubjectInjectCooldownRemaining = subjectInjectCooldownRemaining;
        Portable = portable;
    }
}

[Serializable, NetSerializable]
public enum DnaModifierUiKey
{
    Key,
    Portable,
}

public enum DnaModifierReagentAmount
{
    U1 = 1,
    U5 = 5,
    U10 = 10,
    U25 = 25,
    U50 = 50,
    U100 = 100,
    All,
}
