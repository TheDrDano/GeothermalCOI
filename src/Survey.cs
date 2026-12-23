using System.Linq;
using Mafi;
using Mafi.Core.Entities;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.WellPumps;
using Mafi.Core.Notifications;
using Mafi.Core.Products;
using Mafi.Core.Terrain;
using Mafi.Unity.InputControl.ResVis;

namespace Geothermal
{
    /// <summary>Lets working survey rigs find hot spots. The progress is saved with each spot.</summary>
    internal sealed class Survey
    {
        private readonly VirtualResourceManager m_manager;
        private readonly VirtualResourceProductProto m_heat;
        private readonly EntitiesManager m_entities;
        private readonly INotificationsManager m_notifications;
        private readonly DependencyResolver m_resolver;

        /// <summary>Set by the simulation thread, handled by the main one.</summary>
        private volatile bool m_redrawOverlay;

        public Survey(VirtualResourceManager manager, VirtualResourceProductProto heat, EntitiesManager entities,
            DependencyResolver resolver)
        {
            m_manager = manager;
            m_heat = heat;
            m_entities = entities;
            // Not when needed: the simulation thread must not ask the resolver for things.
            m_notifications = resolver.Resolve<INotificationsManager>();
            m_resolver = resolver;
        }

        /// <summary>Spots were not hidden before 0.3. The ones already in use stay known.</summary>
        public void KeepSpotsWithWells()
        {
            HotSpot[] spots = m_manager.GetAllResourcesFor(m_heat).AsEnumerable().Cast<HotSpot>()
                .Where(s => s.IsFromOldSave).ToArray();
            if (spots.Length == 0) return;

            Tile2i[] wells = m_entities.GetAllEntitiesOfType<WellPump>()
                .Where(w => w.Prototype.Id == GeothermalMod.WellId || w.Prototype.Id == GeothermalMod.PlantId).Select(w => w.Transform.Position.Tile2i).ToArray();
            foreach (HotSpot spot in spots)
            {
                if (wells.Any(spot.Covers)) spot.Discover();
            }
            Log.Info($"Geothermal: updated {spots.Length} hot spots, {spots.Count(s => s.IsDiscovered)} with wells stay known.");
        }

        public void OnNewDay()
        {
            HotSpot[] hidden = m_manager.GetAllResourcesFor(m_heat).AsEnumerable().Cast<HotSpot>()
                .Where(s => !s.IsDiscovered).ToArray();
            if (hidden.Length == 0) return;

            Tile2i[] rigs = m_entities.GetAllEntitiesOfType<Machine>()
                .Where(m => m.Prototype.Id == GeothermalMod.RigId && m.CurrentState == Machine.State.Working)
                .Select(m => m.Transform.Position.Tile2i).ToArray();
            if (rigs.Length == 0) return;

            foreach (HotSpot spot in hidden)
            {
                // Only the closest rig counts, more of them in one place don't search faster.
                Tile2i center = spot.Position.Tile2i;
                if (!spot.SurveyFrom(rigs.OrderBy(r => r.DistanceSqrTo(center)).First())) continue;
                m_notifications.NotifyOnce(GeothermalMod.FoundId);
                m_redrawOverlay = true;
            }
        }

        /// <summary>The overlay only redraws spots whose heat has changed, so it has to be told about new ones.</summary>
        public void OnSync()
        {
            if (!m_redrawOverlay) return;
            m_redrawOverlay = false;
            m_resolver.Resolve<ResVisBarsRenderer>().InvalidateAllResourceBars();
        }
    }
}
