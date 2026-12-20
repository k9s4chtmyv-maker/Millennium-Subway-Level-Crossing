using System.Collections.Generic;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using SubMesh = Game.Prefabs.SubMesh;
using SideLine = Game.Net.SecondaryLane;
using SubLane = Game.Net.SubLane;
using TrackLane = Game.Net.TrackLane;

namespace MetroCrossings
{
    /// Train lanes carry a concrete panel mesh that only shows at level crossings.
    /// Metro lanes have none, so this lends them the train one.
    public partial class CrossingPanelSystem : GameSystemBase
    {
        private EntityQuery m_Lanes;
        private EntityQuery m_NewLanes;
        private bool m_Applied;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Lanes = GetEntityQuery(
                ComponentType.ReadOnly<TrackLaneData>(),
                ComponentType.ReadWrite<NetLaneGeometryData>(),
                ComponentType.ReadWrite<SubMesh>(),
                ComponentType.Exclude<Deleted>());
            m_NewLanes = GetEntityQuery(
                ComponentType.ReadOnly<Created>(),
                ComponentType.ReadOnly<TrackLaneData>(),
                ComponentType.ReadOnly<SubMesh>(),
                ComponentType.Exclude<Deleted>());
        }

        protected override void OnUpdate()
        {
            // As with the roads, the first run takes every lane.
            if (m_Applied ? m_NewLanes.IsEmptyIgnoreFilter : m_Lanes.IsEmptyIgnoreFilter)
                return;
            m_Applied = true;

            using (NativeArray<Entity> lanes = m_Lanes.ToEntityArray(Allocator.Temp))
            {
                if (!FindTrainPanel(lanes, out SubMesh panel, out NetLaneGeometryData trainGeometry))
                {
                    Mod.Log.Warn("No train crossing panel found, so metro crossings keep a plain surface");
                    return;
                }

                int added = 0;
                for (int i = 0; i < lanes.Length; i++)
                {
                    if (EntityManager.GetComponentData<TrackLaneData>(lanes[i]).m_TrackTypes != TrackTypes.Subway)
                        continue;
                    DynamicBuffer<SubMesh> meshes = EntityManager.GetBuffer<SubMesh>(lanes[i]);
                    if (meshes.Length == 0 || HasCrossingMesh(meshes))
                        continue;
                    SubMesh copy = panel;
                    copy.m_RandomSeed = (ushort)meshes.Length;
                    meshes.Add(copy);

                    NetLaneGeometryData geometry = EntityManager.GetComponentData<NetLaneGeometryData>(lanes[i]);
                    geometry.m_Size = math.max(geometry.m_Size, trainGeometry.m_Size);
                    geometry.m_MinLod = math.min(geometry.m_MinLod, trainGeometry.m_MinLod);
                    EntityManager.SetComponentData(lanes[i], geometry);
                    added++;
                }
                Mod.Log.Info("Crossing panels: added to " + added + " metro lane types");
            }
        }

        private bool FindTrainPanel(NativeArray<Entity> lanes, out SubMesh panel, out NetLaneGeometryData geometry)
        {
            for (int i = 0; i < lanes.Length; i++)
            {
                // Other mods may let more vehicles use train track, so only ask for trains.
                if ((EntityManager.GetComponentData<TrackLaneData>(lanes[i]).m_TrackTypes & TrackTypes.Train) == 0)
                    continue;
                DynamicBuffer<SubMesh> meshes = EntityManager.GetBuffer<SubMesh>(lanes[i], true);
                for (int j = 0; j < meshes.Length; j++)
                {
                    if ((meshes[j].m_Flags & SubMeshFlags.RequireLevelCrossing) != 0)
                    {
                        panel = meshes[j];
                        geometry = EntityManager.GetComponentData<NetLaneGeometryData>(lanes[i]);
                        return true;
                    }
                }
            }
            panel = default;
            geometry = default;
            return false;
        }

        private static bool HasCrossingMesh(DynamicBuffer<SubMesh> meshes)
        {
            for (int i = 0; i < meshes.Length; i++)
                if ((meshes[i].m_Flags & SubMeshFlags.RequireLevelCrossing) != 0)
                    return true;
            return false;
        }
    }

    /// The third rail is not part of the track. It is a separate line that the game draws
    /// beside metro lanes. This cuts that line out wherever metro tracks cross a road.
    public partial class ThirdRailGapSystem : GameSystemBase
    {
        private EntityQuery m_LanePrefabs;
        private EntityQuery m_Updated;
        private EntityQuery m_All;
        private PrefabSystem m_PrefabSystem;
        private readonly HashSet<Entity> m_ThirdRails = new HashSet<Entity>();
        private bool m_Loaded;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_LanePrefabs = GetEntityQuery(
                ComponentType.ReadOnly<TrackLaneData>(),
                ComponentType.ReadOnly<SecondaryNetLane>());
            m_Updated = GetEntityQuery(
                ComponentType.ReadOnly<SideLine>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Owner>(),
                ComponentType.ReadOnly<Updated>(),
                ComponentType.Exclude<Deleted>());
            m_All = GetEntityQuery(
                ComponentType.ReadOnly<SideLine>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Owner>(),
                ComponentType.Exclude<Deleted>());
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            m_Loaded = true;
        }

        protected override void OnUpdate()
        {
            bool loaded = m_Loaded;
            m_Loaded = false;
            EntityQuery query = loaded ? m_All : m_Updated;
            if (query.IsEmptyIgnoreFilter)
                return;

            FindThirdRails(loaded);
            int cut = 0;
            using (NativeArray<Entity> lines = query.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!m_ThirdRails.Contains(EntityManager.GetComponentData<PrefabRef>(lines[i]).m_Prefab))
                        continue;
                    bool atCrossing = IsMetroCrossing(EntityManager.GetComponentData<Owner>(lines[i]).m_Owner);
                    bool isCut = EntityManager.HasComponent<CutRange>(lines[i]);
                    if (atCrossing && !isCut)
                    {
                        EntityManager.AddBuffer<CutRange>(lines[i]).Add(new CutRange { m_CurveDelta = new Bounds1(0f, 1f) });
                        cut++;
                    }
                    else if (!atCrossing && isCut)
                    {
                        EntityManager.RemoveComponent<CutRange>(lines[i]);
                    }
                }
            }
            if (loaded)
                Mod.Log.Info("Third rail: cut " + cut + " pieces at crossings while loading");
        }

        /// Collects the lines the game draws beside metro lanes.
        private void FindThirdRails(bool log)
        {
            m_ThirdRails.Clear();
            using (NativeArray<Entity> lanes = m_LanePrefabs.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < lanes.Length; i++)
                {
                    if (EntityManager.GetComponentData<TrackLaneData>(lanes[i]).m_TrackTypes != TrackTypes.Subway)
                        continue;
                    DynamicBuffer<SecondaryNetLane> lines = EntityManager.GetBuffer<SecondaryNetLane>(lanes[i], true);
                    for (int j = 0; j < lines.Length; j++)
                        if ((lines[j].m_Flags & SecondaryNetLaneFlags.Crossing) == 0)
                            m_ThirdRails.Add(lines[j].m_Lane);
                }
            }
            if (!log)
                return;
            foreach (Entity line in m_ThirdRails)
                Mod.Log.Info("Third rail: found line \"" + m_PrefabSystem.GetPrefabName(line) + "\"");
        }

        private bool IsMetroCrossing(Entity owner)
        {
            if (!EntityManager.HasComponent<SubLane>(owner))
                return false;
            DynamicBuffer<SubLane> lanes = EntityManager.GetBuffer<SubLane>(owner, true);
            for (int i = 0; i < lanes.Length; i++)
            {
                Entity lane = lanes[i].m_SubLane;
                if (!EntityManager.HasComponent<TrackLane>(lane)
                    || (EntityManager.GetComponentData<TrackLane>(lane).m_Flags & TrackLaneFlags.LevelCrossing) == 0)
                    continue;
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(lane).m_Prefab;
                if (EntityManager.HasComponent<TrackLaneData>(prefab)
                    && EntityManager.GetComponentData<TrackLaneData>(prefab).m_TrackTypes == TrackTypes.Subway)
                    return true;
            }
            return false;
        }
    }

    /// The third rail's holders are part of the metro sleeper mesh. Where metro tracks cross
    /// each other, the game uses plain sleepers without holders. Marking level crossings the
    /// same way makes it use the plain ones there too.
    public partial class PlainSleeperSystem : GameSystemBase
    {
        private EntityQuery m_Updated;
        private EntityQuery m_All;
        private bool m_Loaded;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Updated = GetEntityQuery(
                ComponentType.ReadWrite<TrackLane>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadOnly<Updated>(),
                ComponentType.Exclude<Deleted>());
            m_All = GetEntityQuery(
                ComponentType.ReadWrite<TrackLane>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.Exclude<Deleted>());
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            m_Loaded = true;
        }

        protected override void OnUpdate()
        {
            EntityQuery query = m_Loaded ? m_All : m_Updated;
            m_Loaded = false;
            if (query.IsEmptyIgnoreFilter)
                return;

            using (NativeArray<Entity> lanes = query.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < lanes.Length; i++)
                {
                    TrackLane lane = EntityManager.GetComponentData<TrackLane>(lanes[i]);
                    if ((lane.m_Flags & TrackLaneFlags.LevelCrossing) == 0 || (lane.m_Flags & TrackLaneFlags.DiamondCrossing) != 0)
                        continue;
                    Entity prefab = EntityManager.GetComponentData<PrefabRef>(lanes[i]).m_Prefab;
                    if (!EntityManager.HasComponent<TrackLaneData>(prefab)
                        || EntityManager.GetComponentData<TrackLaneData>(prefab).m_TrackTypes != TrackTypes.Subway)
                        continue;
                    lane.m_Flags |= TrackLaneFlags.DiamondCrossing;
                    EntityManager.SetComponentData(lanes[i], lane);
                }
            }
        }
    }
}
