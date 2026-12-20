using Content.Server.GameTicking;
using Content.Server.Holiday;
using Content.Shared.Foldable;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Whitelist;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Dumont.Holiday;

public sealed class XmasHatSystem : EntitySystem
{
    [Dependency] private readonly HolidaySystem _holiday = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedStorageSystem _storage = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly FoldableSystem _foldable = default!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;

    private const string HeadSlot = "head";
    private const string BackSlot = "back";

    private static readonly EntProtoId Hat = "ClothingHeadHatSantahat";

    public override void Initialize()
    {
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawn);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
    }

    private void OnPlayerSpawn(PlayerSpawnCompleteEvent ev)
    {
        GiveHat(ev.Mob);
    }

    private void OnPlayerAttached(PlayerAttachedEvent ev)
    {
        var uid = ev.Entity;
        if (Prototype(uid)?.ID != GameTicker.AdminObserverPrototypeName.Id)
            return;

        if (_inventory.TryGetSlotEntity(uid, HeadSlot, out _))
            return;

        GiveHat(uid);
    }

    private void GiveHat(EntityUid uid)
    {
        if (!_holiday.IsCurrentlyHoliday("FestiveSeason") || !_inventory.TryGetSlot(uid, HeadSlot, out var slot))
            return;

        _inventory.TryGetSlotEntity(uid, HeadSlot, out var oldHat);
        if (oldHat is { } old && Prototype(old)?.ID == Hat.Id)
            return;

        var hat = SpawnAtPosition(Hat, Transform(uid).Coordinates);

        if (TryComp<FoldableComponent>(hat, out var foldable))
            _foldable.SetFolded(hat, foldable, true);

        // plasmamen would burn without their helmet :(
        if (_whitelist.IsWhitelistFail(slot.Whitelist, hat))
        {
            StashItem(uid, hat);
            return;
        }

        if (oldHat != null && _inventory.TryUnequip(uid, HeadSlot, silent: true, force: true))
            StashItem(uid, oldHat.Value);

        if (!_inventory.TryEquip(uid, hat, HeadSlot, silent: true, force: true))
            StashItem(uid, hat);
    }

    private void StashItem(EntityUid uid, EntityUid item)
    {
        if (_inventory.TryGetSlotEntity(uid, BackSlot, out var bag) &&
            TryComp<StorageComponent>(bag, out var storage) &&
            _storage.Insert(bag.Value, item, out _, storageComp: storage, playSound: false))
            return;

        _hands.PickupOrDrop(uid, item, checkActionBlocker: false);
    }
}
