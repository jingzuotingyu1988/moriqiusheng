// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：程序化生成测试场地（地面 / 四个搜刮点 / 玩家 / 相机 / 光照）。
// 目的：让你不用摆场景，点 Play 就能跑。★ 正式美术进场后整个文件删掉。
// ============================================================
using UnityEngine;
using Game.UI;
using Game.Companion;
using Game.Core.Bootstrap;

namespace Game.View
{
    public class PlaygroundBuilder : MonoBehaviour
    {
        [Header("点 Play 时自动生成测试场地")]
        public bool BuildOnStart = true;

        [Header("地面倍数（10 = 100 米见方）")]
        public float GroundScale = 10f;

        GameObject _player;
        Transform _playerRoot;
        GameObject _ground;

        void Start()
        {
            if (!BuildOnStart) return;

            EnsureRegionWorld();
            EnsureInteriorWorld();
            BuildGround();
            BuildPlayer();
            BuildCompanion();
            BuildBuildings();
            BuildCamera();
            BuildLight();
            BuildEnemies();
            BuildSpots();          // 放最后：刷怪器已存在，区域里的刷怪数量才能设进去
            BuildUi();

            // 换区域：只重建表现层（地面色 / 搜刮点 / 刷怪数 / 玩家落点）
            Game.Core.Events.EventBus.Subscribe<Game.Core.Events.RegionChangedEvent>(OnRegionChanged);

            Debug.Log("[测试场地] 已生成。WASD 移动，Shift 跑，Tab 开关背包，走到方块旁按 E 搜刮。");
        }

        void EnsureRegionWorld()
        {
            if (RegionWorld.I != null) return;
            var go = new GameObject("RegionWorld");
            go.AddComponent<RegionWorld>();
        }

        /// v0.65：楼内世界（进楼时整层生成在远处，出门再传回来）
        void EnsureInteriorWorld()
        {
            if (InteriorWorld.I != null) return;
            var go = new GameObject("InteriorWorld");
            go.AddComponent<InteriorWorld>();
        }

        void BuildGround()
        {
            var game = GameBootstrap.I;

            float size = GroundScale * 10f;   // 老 Plane 一单位 10 米，乘倍数就是米
            Color baseColor = Game.View.Art.Palette.Ground;
            float bx = 0f, bz = 6f, br = 8f;
            if (game != null)
            {
                if (game.CurrentRegion != null)
                    baseColor = new Color(game.CurrentRegion.GroundR, game.CurrentRegion.GroundG, game.CurrentRegion.GroundB);
                bx = game.BaseCenter.x; bz = game.BaseCenter.z; br = game.BaseRadius;
            }

            // v1.1.1：不再是整块 Plane——程序化网格（顶点色分区 + 轻微起伏 + 网格碰撞）
            var go = new GameObject("TestGround");
            go.transform.position = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = Game.View.Art.GroundMesh.Build(size, baseColor, bx, bz, br);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Game.View.Art.GroundMesh.VertexColorMaterial();
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            _ground = go;

            if (RegionWorld.I != null) RegionWorld.I.RegisterGround(go);

            BuildRoads(size, bx, bz, br);
        }

        /// <summary>v1.1.1：两条路——据点里踩出来的土路 + 出门的柏油残路（断成一截一截）。</summary>
        void BuildRoads(float size, float bx, float bz, float br)
        {
            var root = new GameObject("Roads");
            root.transform.SetParent(_ground.transform, false);

            AddRoad(root.transform, "DirtRoad",
                Game.View.Art.RoadStrip.DirtPath(bx, bz, br), 2.4f,
                Game.View.Art.Palette.Dirt, false, bx, bz, br);

            AddRoad(root.transform, "AsphaltRoad",
                Game.View.Art.RoadStrip.AsphaltPath(bx, bz, br, size * 0.5f), 3.6f,
                Game.View.Art.Palette.Asphalt, true, bx, bz, br);
        }

        void AddRoad(Transform parent, string name, Vector3[] pts, float width, Color color, bool broken,
                     float bx, float bz, float br)
        {
            var mesh = Game.View.Art.RoadStrip.Build(pts, width, color, broken, bx, bz, br);
            if (mesh == null) return;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Game.View.Art.GroundMesh.VertexColorMaterial();
        }

        void OnRegionChanged(Game.Core.Events.RegionChangedEvent e)
        {
            var game = GameBootstrap.I;
            if (game == null || RegionWorld.I == null) return;
            RegionWorld.I.ApplyRegion(game.CurrentRegion, _playerRoot, true);
        }

        void BuildPlayer()
        {
            if (FindObjectOfType<PlayerMover>() != null)
            {
                _playerRoot = FindObjectOfType<PlayerMover>().transform;   // 场上已经有玩家就不重复生成
                return;
            }

            _player = new GameObject("Player");
            _player.transform.position = new Vector3(0f, 1.05f, 0f);

            var cc = _player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = Vector3.zero;

            _player.AddComponent<PlayerMover>();
            _player.AddComponent<GameInteractor>();
            _player.AddComponent<PlayerVehicle>();   // v0.63：按 V 上车自己开
            _player.AddComponent<PlayerDeathSpot>();   // v39：记下死在哪，掉包掉在原地
            _player.AddComponent<PlayerMelee>();
            _player.AddComponent<PlayerShoot>();   // v1.0.2 按 Q 开枪
            _player.AddComponent<PlayerFlashlight>();

            // 只做视觉的胶囊，去掉它的碰撞体，免得和 CharacterController 打架
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            visual.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            var cap = visual.GetComponent<CapsuleCollider>();
            if (cap != null) Destroy(cap);
            visual.transform.SetParent(_player.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            Paint(visual, new Color(0.30f, 0.55f, 0.75f));

            _playerRoot = _player.transform;
        }

        void BuildCompanion()
        {
            if (FindObjectOfType<CompanionBody>() != null) return;

            var game = GameBootstrap.I;
            Vector3 center = game != null ? game.BaseCenter : new Vector3(0f, 0f, 6f);
            float radius = game != null ? game.BaseRadius : 8f;

            // 据点平台：同伴的"干活地点"，以后建城也放这块地上
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "BasePad";
            pad.transform.position = new Vector3(center.x, 0.05f, center.z);
            pad.transform.localScale = new Vector3(6f, 0.1f, 6f);
            Paint(pad, new Color(0.17f, 0.19f, 0.21f));

            BuildBaseRing(center, radius);

            var go = new GameObject("Companion");
            go.transform.position = new Vector3(center.x + 1.8f, 1.05f, center.z - 1f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = Vector3.zero;

            var body = go.AddComponent<CompanionBody>();
            body.FollowTarget = _playerRoot;
            body.WorkPoint = pad.transform;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            visual.transform.localScale = new Vector3(0.65f, 0.9f, 0.65f);
            var cap = visual.GetComponent<CapsuleCollider>();
            if (cap != null) Destroy(cap);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            Paint(visual, new Color(0.85f, 0.66f, 0.30f));

            if (game != null)
            {
                if (game.Companion != null) game.Companion.Body = body;
                game.PlayerPositionProvider = () => _playerRoot != null ? _playerRoot.position : Vector3.zero;
                game.PlayerForwardProvider = () => _playerRoot != null ? _playerRoot.forward : Vector3.forward;
            }
        }

        /// 建筑的容器：读档/新建完，把已有建筑一次性摆出来
        void BuildBuildings()
        {
            var root = new GameObject("Buildings");
            var viz = root.AddComponent<BuildingVisualizer>();
            viz.Root = root.transform;
            viz.Rebuild();          // Awake 阶段已经读过档，这里直接按现状摆

            // v0.82：据点里的人——按 Base.Residents 自己长出来，换岗自己换衣服
            var colony = new GameObject("Colony");
            var cv = colony.AddComponent<ColonyVisual>();
            cv.Root = colony.transform;
        }

        /// 用一圈矮桩把据点边界"画"出来，不依赖任何贴图和材质
        void BuildBaseRing(Vector3 center, float radius)
        {
            int count = 16;
            for (int i = 0; i < count; i++)
            {
                float a = i * (3.1415926f * 2f) / count;
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "BaseEdge_" + i;
                post.transform.position = new Vector3(
                    center.x + (float)System.Math.Cos(a) * radius,
                    0.45f,
                    center.z + (float)System.Math.Sin(a) * radius);
                post.transform.localScale = new Vector3(0.28f, 0.9f, 0.28f);

                var box = post.GetComponent<BoxCollider>();
                if (box != null) Destroy(box);   // 纯视觉，不挡路

                Paint(post, new Color(0.36f, 0.34f, 0.28f));
            }
        }

        /// 搜刮点不再写死在这里：位置、名字、颜色全部来自 regions.json
        void BuildSpots()
        {
            var game = GameBootstrap.I;
            if (game == null || RegionWorld.I == null) return;
            RegionWorld.I.ApplyRegion(game.CurrentRegion, _playerRoot, false);
        }

        void BuildCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
            }

            var rig = cam.GetComponent<CameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<CameraRig>();

            if (_player != null) rig.Target = _player.transform;
            else
            {
                var pm = FindObjectOfType<PlayerMover>();
                if (pm != null) rig.Target = pm.transform;
            }

            // v1.1.0：画面基线（雾 / 环境光 / 远裁）一处设定
            Game.View.Art.RenderSetup.Apply(cam);
        }

        void BuildLight()
        {
            Light light = FindObjectOfType<Light>();
            if (light != null)
            {
                EnsureDayNight(light);
                return;
            }

            var go = new GameObject("Directional Light");
            light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            EnsureDayNight(light);
        }

        /// 给太阳挂上昼夜控制器（只挂一次）
        void EnsureDayNight(Light light)
        {
            if (light == null) return;
            var dn = light.GetComponent<DayNightLight>();
            if (dn == null) dn = light.gameObject.AddComponent<DayNightLight>();
            dn.Sun = light;
            dn.Cam = Camera.main;
        }

        /// 敌人刷新器：天黑出兵，天亮收兵
        void BuildEnemies()
        {
            if (FindObjectOfType<EnemySpawner>() != null) return;

            var go = new GameObject("Enemies");
            var spawner = go.AddComponent<EnemySpawner>();
            spawner.Target = _playerRoot;
        }

        void BuildUi()
        {
            if (FindObjectOfType<UiRoot>() != null) return;
            var go = new GameObject("UI");
            go.AddComponent<UiRoot>();
        }

        static void Paint(GameObject go, Color color)
        {
            // v1.1.0：走材质库，同色共用一份材质，不再每个物体克隆
            Game.View.Art.MatLib.Paint(go, color);
        }
    }
}
