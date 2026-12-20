using System.Reflection;
using Colossal.Logging;
using Game;
using Game.Common;
using Game.Modding;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[assembly: AssemblyTitle("MetroCrossings")]
[assembly: AssemblyVersion("0.2.4.0")]

namespace MetroCrossings
{
    /// Entry point: the game calls OnLoad once at startup.
    public sealed class Mod : IMod
    {
        public static readonly ILog Log = LogManager.GetLogger("MetroCrossings").SetShowsErrorsInUI(false);

        public void OnLoad(UpdateSystem updateSystem)
        {
            Log.Info("Metro Crossings 0.2.4 loading");
            // Right after the game has worked out which networks each road may cross.
            updateSystem.UpdateAfter<RoadLayerSystem, NetInitializeSystem>(SystemUpdatePhase.PrefabUpdate);
            updateSystem.UpdateAfter<CrossingPanelSystem, NetInitializeSystem>(SystemUpdatePhase.PrefabUpdate);
            // Right after the game has marked which track lanes are junctions.
            updateSystem.UpdateAfter<PlainSleeperSystem, LaneOverlapSystem>(SystemUpdatePhase.Modification4B);
            // Once the game has created the third rail pieces, and before they are drawn.
            updateSystem.UpdateAt<ThirdRailGapSystem>(SystemUpdatePhase.Modification5);
            // Right before the game decides whether a drawn line crosses or bridges.
            updateSystem.UpdateBefore<GroundLevelOnlySystem, CourseSplitSystem>(SystemUpdatePhase.PostTool);
        }

        public void OnDispose()
        {
            Log.Info("Metro Crossings unloaded");
        }
    }

    /// Vanilla roads list TrainTrack and TramTrack as networks they can cross, but not
    /// SubwayTrack. This adds it. The game's own level crossing code does the rest.
    public partial class RoadLayerSystem : GameSystemBase
    {
        private EntityQuery m_Roads;
        private EntityQuery m_NewRoads;
        private bool m_Applied;

        public bool ConnectEnabled { get; private set; } = true;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Roads = GetEntityQuery(
                ComponentType.ReadOnly<RoadData>(),
                ComponentType.ReadWrite<NetData>(),
                ComponentType.ReadWrite<NetGeometryData>(),
                ComponentType.Exclude<Deleted>());
            m_NewRoads = GetEntityQuery(
                ComponentType.ReadOnly<Created>(),
                ComponentType.ReadOnly<RoadData>(),
                ComponentType.ReadOnly<NetData>(),
                ComponentType.Exclude<Deleted>());
        }

        protected override void OnUpdate()
        {
            // The first run takes every road. If the mod is added while the game is running,
            // the roads are already there and none of them counts as new.
            if (m_Applied ? m_NewRoads.IsEmptyIgnoreFilter : m_Roads.IsEmptyIgnoreFilter)
                return;
            m_Applied = true;
            Apply();
        }

        public void SetConnectEnabled(bool enabled)
        {
            if (enabled == ConnectEnabled)
                return;
            ConnectEnabled = enabled;
            Apply();
        }

        private void Apply()
        {
            int changed = 0;
            using (NativeArray<Entity> roads = m_Roads.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < roads.Length; i++)
                {
                    NetData net = EntityManager.GetComponentData<NetData>(roads[i]);
                    Layer connect = ConnectEnabled
                        ? net.m_ConnectLayers | Layer.SubwayTrack
                        : net.m_ConnectLayers & ~Layer.SubwayTrack;
                    if (connect != net.m_ConnectLayers)
                    {
                        net.m_ConnectLayers = connect;
                        EntityManager.SetComponentData(roads[i], net);
                        changed++;
                    }

                    // Always on, so crossings that already exist keep their shape.
                    NetGeometryData geometry = EntityManager.GetComponentData<NetGeometryData>(roads[i]);
                    if ((geometry.m_IntersectLayers & Layer.SubwayTrack) == 0)
                    {
                        geometry.m_IntersectLayers |= Layer.SubwayTrack;
                        EntityManager.SetComponentData(roads[i], geometry);
                    }
                }
                Mod.Log.Info("Metro crossings " + (ConnectEnabled ? "on" : "off") + ": updated "
                    + changed + " of " + roads.Length + " road types");
            }
        }
    }

    /// The game stops train tracks from crossing roads in tunnels and on viaducts, but
    /// that rule ignores metros. This switches crossings off while a line is being drawn
    /// at tunnel or viaduct height, so those still pass over or under as normal.
    public partial class GroundLevelOnlySystem : GameSystemBase
    {
        private ToolSystem m_ToolSystem;
        private NetToolSystem m_NetTool;
        private PrefabSystem m_PrefabSystem;
        private RoadLayerSystem m_RoadLayers;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_NetTool = World.GetOrCreateSystemManaged<NetToolSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_RoadLayers = World.GetOrCreateSystemManaged<RoadLayerSystem>();
        }

        protected override void OnUpdate()
        {
            m_RoadLayers.SetConnectEnabled(!IsDrawingOffGround());
        }

        private bool IsDrawingOffGround()
        {
            if (m_ToolSystem.activeTool != m_NetTool || m_NetTool.prefab == null)
                return false;
            if (m_NetTool.actualMode == NetToolSystem.Mode.Replace)
                return false;
            if (!m_PrefabSystem.TryGetComponentData<NetGeometryData>(m_NetTool.prefab, out NetGeometryData geometry))
                return false;
            return math.abs(m_NetTool.elevation) >= geometry.m_ElevationLimit;
        }
    }
}
