using System;
using System.Linq;
using Mafi;
using Mafi.Base;
using Mafi.Collections;
using Mafi.Core;
using Mafi.Core.Entities;
using Mafi.Core.Entities.Static;
using Mafi.Core.Entities.Static.Layout;
using Mafi.Core.Factory.Machines;
using Mafi.Core.Factory.Recipes;
using Mafi.Core.Factory.WellPumps;
using Mafi.Core.Game;
using Mafi.Core.GameLoop;
using Mafi.Core.Mods;
using Mafi.Core.Notifications;
using Mafi.Core.Products;
using Mafi.Core.Prototypes;
using Mafi.Core.Research;
using Mafi.Core.Simulation;
using Mafi.Core.Terrain;
using Mafi.Core.Terrain.Generation;
using Mafi.Unity;

namespace Geothermal
{
    public sealed class GeothermalMod : IMod
    {
        public static readonly Proto.ID HeatId = new Proto.ID("Product_Virtual_Geothermal");
        public static readonly MachineProto.ID WellId = new MachineProto.ID("GeothermalWell");
        public static readonly RecipeProto.ID RecipeId = new RecipeProto.ID("GeothermalSteam");
        public static readonly MachineProto.ID PlantId = new MachineProto.ID("GeothermalPlant");
        public static readonly RecipeProto.ID PlantRecipeId = new RecipeProto.ID("GeothermalPlantSteam");
        public static readonly MachineProto.ID RigId = new MachineProto.ID("GeothermalSurveyRig");
        public static readonly RecipeProto.ID SurveyRecipeId = new RecipeProto.ID("GeothermalSurvey");
        public static readonly Proto.ID TabId = new Proto.ID("GeothermalToolbarTab");
        public static readonly GeneralNotificationProto.ID FoundId = new GeneralNotificationProto.ID("GeothermalSpotFound");
        public static readonly ResearchNodeProto.ID PlantResearchId = new ResearchNodeProto.ID("ResearchGeothermalPlant");
        public static readonly ResearchNodeProto.ID ResearchId = new ResearchNodeProto.ID("ResearchGeothermalWells");

        /// <summary>
        /// Four coal boilers, or two thirds of the first nuclear reactor, which makes 48. Geothermal has to stay behind nuclear:
        /// what a whole spot can give forever is below one reactor as well, see <see cref="HotSpot"/>.
        /// Needs as much water as the steam it makes, like the boilers do.
        /// </summary>
        private const int PLANT_STEAM = 32;
        /// <summary>One and a half coal boilers.</summary>
        private const int WELL_STEAM = 12;

        /// <summary>Brightness of the glowing parts while the well works.</summary>
        private const int GLOW = 3;

        public ModManifest Manifest { get; }
        public bool IsUiOnly => false;
        [Obsolete] public Option<IConfig> ModConfig => Option<IConfig>.None;
        public ModJsonConfig JsonConfig { get; }

        public GeothermalMod(ModManifest manifest)
        {
            Manifest = manifest;
            JsonConfig = new ModJsonConfig(this);
        }

        public void RegisterPrototypes(ProtoRegistrator registrator)
        {
            ProtosDb db = registrator.PrototypesDb;
            ProductProto steam = db.GetOrThrow<ProductProto>(Ids.Products.SteamHi);

            // Not final: wells stay placeable on a spot that has cooled down.
            db.Add(new VirtualResourceProductProto(HeatId, Proto.CreateStr(HeatId, "Geothermal heat"), steam,
                isResourceFinal: false,
                new VirtualResourceProductProto.Gfx(new ColorRgba(235, 80, 20), 10.0.TilesThick())));

            // Next to General and Nuclear. It only shows once something in it is unlocked.
            db.Add(new ToolbarCategoryProto(TabId, Proto.CreateStr(TabId, "Geothermal"), 2f, WellAssets.IconPath("GeothermalTab"),
                parentCategory: db.GetOrThrow<ToolbarCategoryProto>(Ids.ToolbarCategories.Power)));

            WellPumpProto plant = registrator.WellPumpProtoBuilder
                .Start("Geothermal steam plant",
                    "Heat in this hot spot, shared by everything built on it. It refills all the time. Below "
                    + $"{HotSpot.FULL_OUTPUT_PERCENT}% more is taken than the spot can give, and the output drops.", PlantId)
                .Description("Three deep wells with their own separator station. Pumps water down into hot rock and brings it back up as "
                    + "high pressure steam, with no fuel. Cooling towers can return much of the water. Has to be built on a hot spot, which a survey rig can find. The closer its middle is "
                    + "to the center of the spot, the more steam. A spot feeds about one of these forever.")
                .SetCost(new EntityCostsTpl.Builder().CP3(120).Workers(8).MaintenanceT1(6))
                .SetElectricityConsumption(400.Kw())
                .SetMinedProduct(HeatId)
                // A crowded spot settles well above this, so the game's low reserve warning never shows.
                .NotifyWhenBelow(1.Percent())
                .SetCategories(TabId)
                // PlantModel has to stay inside of this.
                .SetLayout(
                    "   [1][1][1][1][1][1][1][1][1][1][3][4][4][3]   ",
                    "   [1][7][7][1][2][2][2][2][2][2][3][4][4][3]   ",
                    "   [1][7][7][1][2][2][2][2][2][2][3][4][4][3]   ",
                    "   [1][2][2][1][1][2][1][1][2][1][3][4][4][3]   ",
                    "A@>[1][1][2][2][2][2][2][2][1][1][3][4][4][3]   ",
                    "B@>[1][2][1][2][1][2][1][1][1][1][3][4][4][3]   ",
                    "   [4][4][4][4][4][4][2][2][2][2][1][1][2][2]   ",
                    "   [4][4][4][4][4][4][2][2][3][2][2][2][2][1]   ",
                    "   [1][1][1][1][1][3][3][2][2][2][1][1][1][1]>@X",
                    "   [1][1][1][1][3][3][3][3][3][3][3][1][1][1]>@Y",
                    "   [1][1][1][1][3][3][3][3][3][3][3][1][1][1]>@Z",
                    "   [1][1][1][1][3][3][3][3][3][3][3][1][1][1]   ")
                .SetPrefabPath(WellAssets.PrefabPath(PlantId.Value))
                .SetCustomIconPath(WellAssets.IconPath(PlantId.Value))
                .AddParticleParams(ParticlesParams.Loop(WellAssets.PlumeName(0)))
                .AddParticleParams(ParticlesParams.Loop(WellAssets.PlumeName(1)))
                .AddParticleParams(ParticlesParams.Loop(WellAssets.PlumeName(2)))
                .AddParticleParams(ParticlesParams.Loop(WellAssets.PlumeName(3)))
                .BuildAndAdd();
            finishWell(plant);

            registrator.RecipeProtoBuilder.Start(PlantRecipeId)
                .AddInput(PLANT_STEAM, Ids.Products.Water)
                .AddOutput(PLANT_STEAM, Ids.Products.SteamHi)
                .BuildAndAdd()
                .BindTo(plant, 10.Seconds());

            // Has the ID of the first well, so the ones in saved games are small plants now.
            WellPumpProto well = registrator.WellPumpProtoBuilder
                .Start("Geothermal plant (small)",
                    "Heat in this hot spot, shared by everything built on it. It refills all the time. Below "
                    + $"{HotSpot.FULL_OUTPUT_PERCENT}% more is taken than the spot can give, and the output drops.", WellId)
                .Description("A single well. Pumps water down into hot rock and brings it back up as high pressure steam, with no fuel. "
                    + "Cooling towers can return much of the water. Has to be built on a hot spot, which a survey rig can find. The closer to its center, the more steam. A spot feeds "
                    + "two or three of these forever, more only share the same steam.")
                .SetCost(new EntityCostsTpl.Builder().CP2(60).Workers(4).MaintenanceT1(3))
                .SetElectricityConsumption(150.Kw())
                .SetMinedProduct(HeatId)
                .NotifyWhenBelow(1.Percent())
                .SetCategories(TabId)
                // Placed wells depend on this shape and the steam port. WellModel has to stay inside of it.
                .SetLayout("   [2][7][7][2]   ", "   [2][7][7][2]   ", "   [2][7][7][2]   ", "A@>[2][4][4][2]>@X",
                    "      [2][2][2]   ", "      [2][2][2]   ")
                .SetPrefabPath(WellAssets.PrefabPath(WellId.Value))
                .SetCustomIconPath(WellAssets.IconPath(WellId.Value))
                .AddParticleParams(ParticlesParams.Loop(WellAssets.PlumeName(0)))
                .AddParticleParams(ParticlesParams.Loop(WellAssets.PlumeName(1)))
                .BuildAndAdd();
            finishWell(well);

            registrator.RecipeProtoBuilder.Start(RecipeId)
                .AddInput(WELL_STEAM, Ids.Products.Water)
                .AddOutput(WELL_STEAM, Ids.Products.SteamHi)
                .BuildAndAdd()
                .BindTo(well, 10.Seconds());

            MachineProto rig = registrator.MachineProtoBuilder
                .Start("Geothermal survey rig", RigId)
                .Description("Finds hot spots for geothermal plants, the closest ones first. The first month covers the ground "
                    + $"around it, and after about eight months it has searched {HotSpot.SURVEY_REACH} tiles in every direction. "
                    + "Then tear it down or build one elsewhere. Uses up mechanical parts as drill bits.")
                .SetCost(new EntityCostsTpl.Builder().CP2(20).Workers(4).MaintenanceT1(2))
                .SetElectricityConsumption(100.Kw())
                .SetCategories(TabId)
                // RigModel has to stay inside of this.
                .SetLayout("   [2][2][2][2]", "A#>[2][7][7][2]", "   [2][7][7][2]", "   [2][2][2][2]")
                .SetPrefabPath(WellAssets.PrefabPath(RigId.Value))
                .SetCustomIconPath(WellAssets.IconPath(RigId.Value))
                .ShowVirtualResourcesOnCreation(db.GetOrThrow<VirtualResourceProductProto>(HeatId))
                .BuildAndAdd();
            rig.AddParam(DisableQuickBuildParam.Instance);

            registrator.RecipeProtoBuilder.Start(SurveyRecipeId)
                .AddInput(1, Ids.Products.MechanicalParts)
                .BuildAndAdd()
                .BindTo(rig, 20.Seconds());

            registrator.NotificationProtoBuilder
                .Start("Geothermal hot spot found, see the resource overlay", FoundId)
                .SetType(NotificationType.OneTimeOnly)
                .SetStyle(NotificationStyle.Success)
                .AddIcon(steam.Graphics.IconPath)
                .BuildAndAdd();

            registrator.ResearchNodeProtoBuilder.Start("Geothermal wells", ResearchId, costMonths: 48)
                .Description("Find hot spots under the island and pump water through them to make steam.")
                .AddParents(db.GetOrThrow<ResearchNodeProto>(Ids.Research.WaterRecovery))
                .AddMachineToUnlock(WellId, unlockAllRecipes: true)
                .AddMachineToUnlock(RigId, unlockAllRecipes: true)
                .SetGridPosition(new Vector2i(68, 33))
                .BuildAndAdd();

            // Costs more than Power generation III and much less than the nuclear reactor.
            registrator.ResearchNodeProtoBuilder.Start("Geothermal steam plant", PlantResearchId, costMonths: 84)
                .Description("Three deep wells and a separator station in one big plant.")
                .AddParents(db.GetOrThrow<ResearchNodeProto>(ResearchId), db.GetOrThrow<ResearchNodeProto>(Ids.Research.PowerGeneration3))
                .AddMachineToUnlock(PlantId, unlockAllRecipes: true)
                .SetGridPosition(new Vector2i(80, 33))
                .BuildAndAdd();
        }

        private static void finishWell(WellPumpProto well)
        {
            well.AddParam(DisableQuickBuildParam.Instance);
            // The well pump builder has no option for this. Without it the glow would simply stay on.
            typeof(MachineProto).GetField(nameof(MachineProto.EmissionWhenRunning))?.SetValue(well, GLOW);
        }

        public void RegisterDependencies(DependencyResolverBuilder depBuilder, ProtosDb protosDb, bool gameWasLoaded) { }

        public void EarlyInit(DependencyResolver resolver)
        {
            if (resolver.TryResolve(out AssetsDb assetsDb)) WellAssets.Register(assetsDb);
        }

        public void Initialize(DependencyResolver resolver, bool gameWasLoaded)
        {
            var manager = resolver.Resolve<VirtualResourceManager>();
            var terrain = resolver.Resolve<TerrainManager>();
            var heat = resolver.Resolve<ProtosDb>().GetOrThrow<VirtualResourceProductProto>(HeatId);
            // Only used when the spots are first added, so an old save without a seed must not fail to load over it.
            string seed = resolver.TryResolve(out RandomProvider random) ? random.MasterSeed : RandomSeedConfig.DEFAULT_SEED;

            var entities = resolver.Resolve<EntitiesManager>();
            var survey = new Survey(manager, heat, entities, resolver);
            var water = new WaterSupply(entities, resolver.Resolve<ProtosDb>().GetOrThrow<ProductProto>(Ids.Products.Water));

            // By then the terrain and the vanilla deposits exist, and the overlay has not read the deposits yet.
            resolver.Resolve<IGameLoopEvents>().RegisterInitState(this,
                () =>
                {
                    HotSpotInstaller.InstallIfMissing(manager, heat, terrain, seed);
                    survey.KeepSpotsWithWells();
                    water.AddInletsToOldPlants();
                    foreach (HotSpot spot in manager.GetAllResourcesFor(heat).AsEnumerable().Cast<HotSpot>())
                    {
                        spot.Water = water;
                        water.UpdateSpeeds(spot);
                    }
                });

            // Not saved, because this runs again on every load.
            resolver.Resolve<ICalendar>().NewDay.AddNonSaveable(this, () =>
            {
                foreach (HotSpot spot in manager.GetAllResourcesFor(heat).AsEnumerable().Cast<HotSpot>())
                {
                    spot.OnNewDay();
                    water.UpdateSpeeds(spot);
                }
                survey.OnNewDay();
            });
            resolver.Resolve<IGameLoopEvents>().SyncUpdate.AddNonSaveable(this, _ => survey.OnSync());
            resolver.Resolve<IGameLoopEvents>().RenderUpdate.AddNonSaveable(this,
                time => FanSpinner.DeltaSeconds = time.IsGamePaused ? 0 : time.FrameTimeSec * time.GameSpeedMult);
        }

        public void MigrateJsonConfig(VersionSlim savedVersion, Dict<string, object> savedValues) { }

        public void Dispose() { }
    }
}
