using Content.Server.Holiday.Christmas;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;

namespace Content.Server._Dumont.Holiday;

// nao da pra adicionar uma tag pelo prototype de trabalho como da pra adicionar componente :)

public sealed class SantaTagSystem : EntitySystem
{
    [Dependency] private readonly TagSystem _tag = default!;

    private static readonly ProtoId<TagPrototype> SantaTag = "SantaClaus";

    public override void Initialize()
    {
        SubscribeLocalEvent<SantaComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(Entity<SantaComponent> ent, ref MapInitEvent args)
    {
        _tag.AddTag(ent, SantaTag);
    }
}
