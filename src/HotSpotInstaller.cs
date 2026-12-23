using System;
using System.Linq;
using System.Reflection;
using Mafi;
using Mafi.Collections;
using Mafi.Collections.ImmutableCollections;
using Mafi.Core;
using Mafi.Core.Products;
using Mafi.Core.Terrain;
using Mafi.Core.Terrain.Generation;

namespace Geothermal
{
    /// <summary>
    /// Adds hot spots to the game's deposits, once per game. From then on they are saved with the others. The game only
    /// takes deposits from the map file, so this has to set two private fields.
    /// </summary>
    internal static class HotSpotInstaller
    {
        public static void InstallIfMissing(VirtualResourceManager manager, VirtualResourceProductProto heat,
            TerrainManager terrain, string seed)
        {
            if (manager.GetAllResourcesFor(heat).IsNotEmpty) return;

            ImmutableArray<IVirtualTerrainResource> spots = new HotSpotGenerator(seed)
                .Generate(terrain.TerrainWidth, terrain.TerrainHeight, (x, y) =>
                {
                    var tile = new Tile2i(x, y);
                    return !terrain.IsOffLimitsOrInvalid(tile) && !terrain.IsOcean(tile);
                })
                .Select(s => (IVirtualTerrainResource)new HotSpot(heat,
                    new Tile2i(s.X, s.Y).ExtendHeight(terrain.GetHeight(new Tile2i(s.X, s.Y)).TilesHeightFloored),
                    s.Radius, s.PeakPercent))
                .ToImmutableArray();
            if (spots.IsEmpty)
            {
                Log.Warning("Geothermal: no land found for hot spots.");
                return;
            }

            add(manager, heat, spots);
            Log.Info($"Geothermal: added {spots.Length} hot spots.");
        }

        private static void add(VirtualResourceManager manager, VirtualResourceProductProto heat,
            ImmutableArray<IVirtualTerrainResource> spots)
        {
            FieldInfo allField = getField("m_virtualResources", typeof(ImmutableArray<IVirtualTerrainResource>));
            FieldInfo mapField = getField("m_virtualResourcesMap",
                typeof(Dict<VirtualResourceProductProto, ImmutableArray<IVirtualTerrainResource>>));
            var all = (ImmutableArray<IVirtualTerrainResource>)allField.GetValue(manager);
            var map = (Dict<VirtualResourceProductProto, ImmutableArray<IVirtualTerrainResource>>)mapField.GetValue(manager);

            allField.SetValue(manager, all.AsEnumerable().Concat(spots.AsEnumerable()).ToImmutableArray());
            map[heat] = spots;
        }

        private static FieldInfo getField(string name, Type type)
        {
            FieldInfo field = typeof(VirtualResourceManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null || field.FieldType != type)
                throw new InvalidOperationException(
                    $"Geothermal does not work with this game version: VirtualResourceManager.{name} has changed.");
            return field;
        }
    }
}
