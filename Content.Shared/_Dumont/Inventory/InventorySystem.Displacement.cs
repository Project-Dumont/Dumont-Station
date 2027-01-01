using Content.Shared.DisplacementMap;
using Content.Shared.Inventory;

namespace Content.Shared.Inventory;

public partial class InventorySystem
{
    public void SetDisplacement(Entity<InventoryComponent> ent, string slot, DisplacementData? data)
    {
        if (data == null)
            ent.Comp.Displacements.Remove(slot);
        else
            ent.Comp.Displacements[slot] = data;

        Dirty(ent);
    }
}
