using Content.Server.DeviceNetwork.Systems;
using Content.Shared.DeviceNetwork;
using Content.Shared.DeviceNetwork.Components;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.UserInterface;
using Content.Server.Fax;
using Content.Shared.Fax.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._Dumont.Fax;

public sealed class BorgFaxSystem : EntitySystem
{
    [Dependency] private readonly DeviceNetworkSystem _deviceNetwork = default!;
    [Dependency] private readonly FaxSystem _fax = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private const int MaxFaxNameLength = 20;
    private const int MaxDepth = 8;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BorgFaxComponent, MapInitEvent>(OnMapInit, after: new[] { typeof(DeviceNetworkSystem) });
        SubscribeLocalEvent<BorgFaxComponent, EntParentChangedMessage>(OnParentChanged);
        SubscribeLocalEvent<BorgFaxComponent, ActivatableUIOpenAttemptEvent>(OnUiOpenAttempt);
        SubscribeLocalEvent<EntityRenamedEvent>(OnRenamed);
        SubscribeLocalEvent<BorgModuleComponent, EntParentChangedMessage>(OnModuleParentChanged);
    }

    private void OnMapInit(Entity<BorgFaxComponent> ent, ref MapInitEvent args)
    {
        UpdateFax(ent);
    }

    private void OnParentChanged(Entity<BorgFaxComponent> ent, ref EntParentChangedMessage args)
    {
        UpdateFax(ent);
    }

    private void OnUiOpenAttempt(Entity<BorgFaxComponent> ent, ref ActivatableUIOpenAttemptEvent args)
    {
        if (GetChassis(ent) == null)
            args.Cancel();
    }

    private void OnRenamed(ref EntityRenamedEvent args)
    {
        if (!HasComp<BorgChassisComponent>(args.Uid))
            return;

        var query = EntityQueryEnumerator<BorgFaxComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (GetChassis(uid) == args.Uid)
                UpdateFax((uid, comp));
        }
    }

    // Removing a module only changes the module's parent, so the fax inside it is not notified.
    private void OnModuleParentChanged(Entity<BorgModuleComponent> module, ref EntParentChangedMessage args)
    {
        var query = EntityQueryEnumerator<BorgFaxComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (Transform(uid).ParentUid == module.Owner)
                UpdateFax((uid, comp));
        }
    }

    private EntityUid? GetChassis(EntityUid uid)
    {
        var current = uid;
        for (var i = 0; i < MaxDepth; i++)
        {
            var parent = Transform(current).ParentUid;
            if (!parent.IsValid())
                return null;

            if (HasComp<BorgChassisComponent>(parent))
                return parent;

            current = parent;
        }

        return null;
    }

    private void UpdateFax(Entity<BorgFaxComponent> ent)
    {
        if (!TryComp<FaxMachineComponent>(ent, out var fax))
            return;

        var chassis = GetChassis(ent);
        var online = chassis != null;

        var nameChanged = false;
        if (chassis != null)
        {
            var name = Name(chassis.Value);
            if (name.Length > MaxFaxNameLength)
                name = name[..MaxFaxNameLength];

            if (fax.FaxName != name)
            {
                fax.FaxName = name;
                nameChanged = true;
            }
        }

        fax.ResponsePings = online;

        if (ent.Comp.Online == online && !nameChanged)
            return;

        ent.Comp.Online = online;

        if (TryComp<DeviceNetworkComponent>(ent, out var device) && device.ReceiveFrequencyId is { } frequencyId)
        {
            uint? frequency = online ? _proto.Index(frequencyId).Frequency : null;
            _deviceNetwork.SetReceiveFrequency(ent, frequency, device);
        }

        fax.DestinationFaxAddress = null;
        fax.KnownFaxes.Clear();

        if (online)
            _fax.Refresh(ent, fax);
    }
}
