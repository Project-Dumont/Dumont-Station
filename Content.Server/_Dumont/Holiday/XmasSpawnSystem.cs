using System.Numerics;
using Content.Server.Atmos.Components;
using Content.Server.Holiday;
using Content.Server.Station.Events;
using Content.Shared.Atmos;
using Content.Shared.Construction;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.Placeable;
using Content.Shared.SubFloor;
using Content.Shared.Tag;
using Content.Trauma.Shared.Areas;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Dumont.Holiday;


public sealed partial class XmasSpawnSystem : EntitySystem
{
    [Dependency] private HolidaySystem _holiday = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ITileDefinitionManager _tileDef = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private TileSystem _tile = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private AreaSystem _area = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    // Chances are per valid tile.
    private const float PresentChance = 0.004f;
    private const float ChristmasPresentChance = 0.01f;
    private const float SnowPuddleChance = 0.007f;
    private const float SnowCornerChance = 0.17f;
    private const float TreeChance = 0.03f;
    private const float LightsChance = 0.12f;
    private const float TinselChance = 0.85f; // per group of windows

    private static readonly EntProtoId Present = "PresentRandomUnsafe";
    private static readonly EntProtoId Tree = "DecoratedFirTree";
    private static readonly Vector2 TreeOffset = new(0f, 0.5f);
    private static readonly EntProtoId BarArea = "AreaBar";
    private static readonly ProtoId<TagPrototype> WallTag = "Wall";
    private static readonly ProtoId<TagPrototype> WindowTag = "Window";
    private static readonly ProtoId<TagPrototype> DiagonalTag = "Diagonal";
    private const string SnowTile = "FloorXmasSnow";

    private static readonly EntProtoId[] BarFood =
    [
        "FoodCakeChristmas", "DrinkEggnog", "DrinkEggnog", "DrinkHotCoco", "DrinkHotCoco",
        "FoodBakedCookie", "FoodBakedCookie", "FoodBakedCookie"
    ];

    // Each one has 6 pieces, numbered 1 to 6, that connect into a strand from left to right.
    private const int StrandPieces = 6;
    private static readonly string[] Lights = ["ChristmasLightsWhite", "ChristmasLightsRed", "ChristmasLightsBlue"];
    private static readonly string[] Tinsel = ["ChristmasTinselWhite", "ChristmasTinselRed", "ChristmasTinselBlue"];

    private static readonly Vector2i[] Sides = [Vector2i.Up, Vector2i.Right, Vector2i.Down, Vector2i.Left];

    private readonly Dictionary<Vector2i, TileRef> _floors = new();
    private readonly HashSet<Vector2i> _walls = new();
    private readonly HashSet<Vector2i> _windows = new();

    public override void Initialize()
    {
        SubscribeLocalEvent<StationPostInitEvent>(OnStationPostInit);
    }

    // Only fires for real stations in a round, so mapping mode never gets the spawns saved into the map.
    private void OnStationPostInit(ref StationPostInitEvent ev)
    {
        if (!_holiday.IsCurrentlyHoliday("FestiveSeason"))
            return;

        foreach (var grid in ev.Station.Comp.Grids)
        {
            if (TryComp<MapGridComponent>(grid, out var gridComp))
                Decorate((grid, gridComp));
        }
    }

    private void Decorate(Entity<MapGridComponent> grid)
    {
        _floors.Clear();
        _walls.Clear();
        _windows.Clear();

        foreach (var tile in _map.GetAllTiles(grid, grid.Comp))
        {
            if (_turf.IsSpace(tile))
                continue;

            // Impassable instead of Opaque so windows count too.
            if (!_turf.IsTileBlocked(tile, CollisionGroup.Impassable))
                _floors.Add(tile.GridIndices, tile);
            else if (HasWall(grid, tile.GridIndices))
                _walls.Add(tile.GridIndices);
            else if (IsBareWindow(tile))
                _windows.Add(tile.GridIndices);
        }

        SpawnBarFood(grid);
        SpawnLights(grid);
        SpawnTinsel(grid);

        var presentChance = _holiday.IsCurrentlyHoliday("Christmas") ? ChristmasPresentChance : PresentChance;
        foreach (var (pos, tile) in _floors)
        {
            var corner = IsCorner(pos);

            if (corner && _random.Prob(SnowCornerChance))
                SpawnSnow(pos, _random.Next(1, 4));
            else if (_random.Prob(SnowPuddleChance))
                SpawnSnow(pos, _random.Next(4, 10));

            if (corner && _random.Prob(TreeChance) && IsFree(grid, tile))
                SpawnTree(_turf.GetTileCenter(tile));
            else if (_random.Prob(presentChance))
                SpawnAtPosition(Present, _turf.GetTileCenter(tile));
        }
    }

    /// <summary>
    /// The trunk is drawn almost a tile below the tree's center, so it's moved up to not cover what's below.
    /// </summary>
    private void SpawnTree(EntityCoordinates coords)
    {
        var tree = SpawnAtPosition(Tree, coords);

        // Anchored entities snap back to the tile's center. Keeping the physics as is means it still can't be pushed.
        _transform.Unanchor(tree, Transform(tree), setPhysics: false);
        _transform.SetLocalPosition(tree, coords.Position + TreeOffset);
    }

    /// <summary>
    /// Grows a blob of snow from the starting tile.
    /// </summary>
    private void SpawnSnow(Vector2i start, int size)
    {
        var snow = (ContentTileDefinition) _tileDef[SnowTile];
        var open = new List<Vector2i> { start };
        var seen = new HashSet<Vector2i> { start };

        while (size > 0 && open.Count > 0)
        {
            var pos = _random.PickAndTake(open);

            // Bare plating stays as is, snow would hide the cables and pipes.
            if (!_floors.TryGetValue(pos, out var tile) || _turf.GetContentTileDefinition(tile).IsSubFloor)
                continue;

            _tile.ReplaceTile(tile, snow);
            size--;

            foreach (var side in Sides)
            {
                if (seen.Add(pos + side))
                    open.Add(pos + side);
            }
        }
    }

    /// <summary>
    /// Hangs strands of lights along walls that have floor below them.
    /// </summary>
    private void SpawnLights(Entity<MapGridComponent> grid)
    {
        var used = new HashSet<Vector2i>();
        foreach (var start in _walls)
        {
            if (!_random.Prob(LightsChance))
                continue;

            var strand = _random.Pick(Lights);
            var length = _random.Next(3, StrandPieces + 1);
            for (var i = 0; i < length; i++)
            {
                var pos = start + new Vector2i(i, 0);
                if (!_walls.Contains(pos) || !_floors.ContainsKey(pos + Vector2i.Down) || !used.Add(pos))
                    break;

                SpawnAtPosition($"{strand}{i + 1}", _map.GridTileToLocal(grid, grid.Comp, pos));
            }
        }
    }

    /// <summary>
    /// Covers whole groups of side by side windows with tinsel.
    /// </summary>
    private void SpawnTinsel(Entity<MapGridComponent> grid)
    {
        foreach (var start in _windows)
        {
            // Only the leftmost window of a group with at least two of them.
            if (_windows.Contains(start + Vector2i.Left) || !_windows.Contains(start + Vector2i.Right))
                continue;

            if (!_random.Prob(TinselChance))
                continue;

            var strand = _random.Pick(Tinsel);
            var pos = start;
            for (var i = 0; _windows.Contains(pos); i++, pos += Vector2i.Right)
            {
                SpawnAtPosition($"{strand}{i % StrandPieces + 1}", _map.GridTileToLocal(grid, grid.Comp, pos));
            }
        }
    }

    private void SpawnBarFood(Entity<MapGridComponent> grid)
    {
        var tables = new List<EntityCoordinates>();
        foreach (var (pos, tile) in _floors)
        {
            var center = _turf.GetTileCenter(tile);
            if (_area.GetArea(grid, center) is { } area && _area.GetAreaPrototype(area) == BarArea && HasTable(grid, pos))
                tables.Add(center);
        }

        if (tables.Count == 0)
            return;

        foreach (var food in BarFood)
        {
            SpawnAtPosition(food, _random.Pick(tables));
        }
    }

    /// <summary>
    /// A corner of an open room: two touching walls with floor on every other side,
    /// so nothing here can block a door or a hallway.
    /// </summary>
    private bool IsCorner(Vector2i pos)
    {
        for (var i = 0; i < Sides.Length; i++)
        {
            var a = Sides[i];
            var b = Sides[(i + 1) % Sides.Length];
            if (_walls.Contains(pos + a) && _walls.Contains(pos + b) &&
                _floors.ContainsKey(pos - a) && _floors.ContainsKey(pos - b) && _floors.ContainsKey(pos - a - b))
                return true;
        }

        return false;
    }

    /// <summary>
    /// True if there is nothing but the floor's own cables and pipes on the tile.
    /// </summary>
    private bool IsFree(Entity<MapGridComponent> grid, TileRef tile)
    {
        // Lockers and crates aren't anchored.
        if (_turf.IsTileBlocked(tile, CollisionGroup.MobMask))
            return false;

        var anchored = _map.GetAnchoredEntities(grid, tile.GridIndices);
        while (anchored.MoveNext(out var uid))
        {
            if (!HasComp<SubFloorHideComponent>(uid) && !HasComp<AreaComponent>(uid))
                return false;
        }

        return true;
    }

    /// <summary>
    /// True if the tile has a full window and nothing else on it, like shutters, curtains or signs.
    /// </summary>
    private bool IsBareWindow(TileRef tile)
    {
        var window = false;
        foreach (var uid in _turf.GetEntitiesInTile(_turf.GetTileCenter(tile), LookupFlags.All))
        {
            if (_tag.HasTag(uid, WindowTag))
            {
                // Directional and diagonal windows don't fill the tile.
                if (_tag.HasTag(uid, DiagonalTag) ||
                    !TryComp<AirtightComponent>(uid, out var airtight) ||
                    airtight.InitialAirBlockedDirection != (int) AtmosDirection.All)
                    return false;

                window = true;
            }
            else if (!HasComp<SharedCanBuildWindowOnTopComponent>(uid) && // grilles
                     !HasComp<SubFloorHideComponent>(uid) &&
                     !HasComp<AreaComponent>(uid))
            {
                return false;
            }
        }

        return window;
    }

    private bool HasWall(Entity<MapGridComponent> grid, Vector2i pos)
    {
        var anchored = _map.GetAnchoredEntities(grid, pos);
        while (anchored.MoveNext(out var uid))
        {
            if (_tag.HasTag(uid.Value, WallTag))
                return true;
        }

        return false;
    }

    private bool HasTable(Entity<MapGridComponent> grid, Vector2i pos)
    {
        var anchored = _map.GetAnchoredEntities(grid, pos);
        while (anchored.MoveNext(out var uid))
        {
            if (HasComp<PlaceableSurfaceComponent>(uid))
                return true;
        }

        return false;
    }
}
