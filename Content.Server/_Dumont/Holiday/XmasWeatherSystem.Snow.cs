using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.Station.Components;
using Content.Shared.SubFloor;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server._Dumont.Holiday;

public sealed partial class XmasWeatherSystem
{
    [Dependency] private ITileDefinitionManager _tileDef = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TileSystem _tile = default!;
    [Dependency] private TurfSystem _turf = default!;

    private const float SnowCoverage = 0.5f; // how much of the valid tiles get covered
    private const float SpacedPressure = 5f; // kPa
    private const string SnowTile = "FloorXmasSnow";

    private static readonly TimeSpan SnowRefreshDelay = TimeSpan.FromMinutes(1);

    private static readonly Vector2i[] Sides = [Vector2i.Up, Vector2i.Right, Vector2i.Down, Vector2i.Left];

    private void UpdateSnow(Entity<XmasWeatherComponent, StationDataComponent> station, TimeSpan now)
    {
        var comp = station.Comp1;
        if (now >= comp.NextSnowRefresh)
        {
            comp.NextSnowRefresh = now + SnowRefreshDelay;
            RefreshSnowTiles(station);

            // Spread over the whole blizzard, however many tiles there are.
            comp.SnowDelay ??= (comp.StormEnd - now) / Math.Max(1f, comp.SnowTiles.Count * SnowCoverage);
        }

        if (now < comp.NextSnow || comp.SnowTiles.Count == 0)
            return;

        comp.NextSnow = now + (comp.SnowDelay ?? TimeSpan.Zero);

        var (gridUid, pos) = comp.SnowTiles[^1];
        comp.SnowTiles.RemoveAt(comp.SnowTiles.Count - 1);

        // things may have been built there since the last refresh.
        if (TryComp<MapGridComponent>(gridUid, out var grid) &&
            CanSnow((gridUid, grid), pos) &&
            _map.TryGetTileRef(gridUid, grid, pos, out var tile))
            _tile.ReplaceTile(tile, (ContentTileDefinition) _tileDef[SnowTile]);
    }

    private void RefreshSnowTiles(Entity<XmasWeatherComponent, StationDataComponent> station)
    {
        var tiles = station.Comp1.SnowTiles;
        tiles.Clear();

        foreach (var gridUid in station.Comp2.Grids)
        {
            if (!TryComp<MapGridComponent>(gridUid, out var gridComp))
                continue;

            var grid = new Entity<MapGridComponent>(gridUid, gridComp);
            var found = new HashSet<Vector2i>();
            var spaced = new Queue<Vector2i>();

            foreach (var tile in _map.GetAllTiles(gridUid, gridComp))
            {
                var pos = tile.GridIndices;
                if (_turf.IsSpace(tile) || !IsNearSpace(grid, pos) || !IsOpen(grid, pos))
                    continue;

                found.Add(pos);
                if (TouchesSpace(grid, pos))
                    spaced.Enqueue(pos);
            }

            // follow the vacuum inside from the tiles that touch space.
            // only checking the pressure would also get sealed places like burn chambers.
            var visited = new HashSet<Vector2i>(spaced);
            while (spaced.TryDequeue(out var pos))
            {
                foreach (var side in Sides)
                {
                    var next = pos + side;
                    if (!visited.Add(next) || !IsOpen(grid, next) || !IsSpaced(grid, next))
                        continue;

                    found.Add(next);
                    spaced.Enqueue(next);
                }
            }

            foreach (var pos in found)
            {
                if (CanSnow(grid, pos))
                    tiles.Add((gridUid, pos));
            }
        }

        _random.Shuffle(tiles);
    }

    /// <summary>
    /// true for open tiles that arent snow yet
    /// </summary>
    private bool CanSnow(Entity<MapGridComponent> grid, Vector2i pos)
    {
        if (!IsOpen(grid, pos) || !_map.TryGetTileRef(grid, grid.Comp, pos, out var tile))
            return false;

        var def = _turf.GetContentTileDefinition(tile);
        return def.ID != SnowTile && (!def.IsSubFloor || !HasSubFloor(grid, pos));
    }

    /// <summary>
    /// True if the tile touches space, or touches something that does, e.g an outer wall.
    /// </summary>
    private bool IsNearSpace(Entity<MapGridComponent> grid, Vector2i pos)
    {
        if (TouchesSpace(grid, pos))
            return true;

        foreach (var side in Sides)
        {
            if (TouchesSpace(grid, pos + side))
                return true;
        }

        return false;
    }

    private bool IsSpaced(Entity<MapGridComponent> grid, Vector2i pos)
    {
        return _atmos.GetTileMixture(grid.Owner, null, pos) is not { } air || air.Pressure < SpacedPressure;
    }

    private bool IsSpace(Entity<MapGridComponent> grid, Vector2i pos)
    {
        return !_map.TryGetTileRef(grid, grid.Comp, pos, out var tile) || _turf.IsSpace(tile);
    }

    private bool IsOpen(Entity<MapGridComponent> grid, Vector2i pos)
    {
        return !IsSpace(grid, pos) && !_turf.IsTileBlocked(grid, pos, CollisionGroup.Impassable, grid.Comp);
    }

    private bool TouchesSpace(Entity<MapGridComponent> grid, Vector2i pos)
    {
        foreach (var side in Sides)
        {
            if (IsSpace(grid, pos + side))
                return true;
        }

        return false;
    }

    private bool HasSubFloor(Entity<MapGridComponent> grid, Vector2i pos)
    {
        var anchored = _map.GetAnchoredEntities(grid, pos);
        while (anchored.MoveNext(out var uid))
        {
            if (HasComp<SubFloorHideComponent>(uid))
                return true;
        }

        return false;
    }
}
