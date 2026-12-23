using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mafi;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.WellPumps;
using Mafi.Core.Products;

namespace Geothermal
{
    /// <summary>
    /// The water that plants pump down to be heated. The game's well pumps show the inputs of their recipe and take them in,
    /// but never check or use them, so <see cref="HotSpot"/> does that through this when a plant asks it for steam.
    /// </summary>
    internal sealed class WaterSupply
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly EntitiesManager m_entities;
        private readonly ProductProto m_water;
        private readonly FieldInfo m_inputBuffers;
        private readonly MethodInfo m_rebuildPorts;
        private readonly MethodInfo m_rebuildRecipes;
        private readonly Dictionary<Tile2i, WellPump> m_plants = new Dictionary<Tile2i, WellPump>();

        public WaterSupply(EntitiesManager entities, ProductProto water)
        {
            m_entities = entities;
            m_water = water;
            m_inputBuffers = typeof(Machine).GetField("m_inputBuffers", PRIVATE);
            m_rebuildPorts = typeof(LayoutEntity).GetMethod("Load_rebuildPorts", PRIVATE, null, Type.EmptyTypes, null);
            m_rebuildRecipes = typeof(Machine).GetMethod("rebuildRecipes", PRIVATE, null, new[] { typeof(bool), typeof(bool) }, null);
            if (m_inputBuffers?.FieldType != typeof(LystStruct<Machine.MachineInputBuffer>) || m_rebuildPorts == null || m_rebuildRecipes == null)
                throw new InvalidOperationException("Geothermal does not work with this game version: Machine has changed.");
        }

        public bool Has(Tile2i position, Quantity quantity) =>
            tryGetPlant(position, out WellPump plant) && plant.GetInputQuantityFor(m_water) >= quantity;

        public void Use(Tile2i position, Quantity quantity)
        {
            if (!tryGetPlant(position, out WellPump plant)) return;
            foreach (Machine.MachineInputBuffer buffer in (LystStruct<Machine.MachineInputBuffer>)m_inputBuffers.GetValue(plant))
            {
                if (buffer.Product != m_water) continue;
                ProductQuantity used = m_water.WithQuantity(buffer.RemoveAsMuchAs(quantity));
                plant.Context.ProductsManager.ProductDestroyed(plant, used.Product, used.Quantity, DestroyReason.General);
                return;
            }
        }

        /// <summary>Buildings keep the inlets and outlets they were saved with. Plants from before 0.6 have no water inlets.</summary>
        public void AddInletsToOldPlants()
        {
            WellPump[] old = m_entities.GetAllEntitiesOfType<WellPump>()
                .Where(p => isOurs(p) && p.Ports.Length != p.Prototype.Ports.Length).ToArray();
            foreach (WellPump plant in old)
            {
                m_rebuildPorts.Invoke(plant, null);
                // The steam outlets are new objects now, and the output has to be told.
                m_rebuildRecipes.Invoke(plant, new object[] { true, false });
            }
            if (old.Length > 0) Log.Info($"Geothermal: added water inlets to {old.Length} plants.");
        }

        private static bool isOurs(WellPump pump) =>
            pump.Prototype.Id == GeothermalMod.WellId || pump.Prototype.Id == GeothermalMod.PlantId;

        private bool tryGetPlant(Tile2i position, out WellPump plant)
        {
            if (m_plants.TryGetValue(position, out plant) && !plant.IsDestroyed) return true;
            m_plants.Clear();
            foreach (WellPump p in m_entities.GetAllEntitiesOfType<WellPump>())
                if (isOurs(p) && !p.IsDestroyed) m_plants[p.Transform.Position.Tile2i] = p;
            return m_plants.TryGetValue(position, out plant);
        }
    }
}
