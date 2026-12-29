// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：按区域配置重建"场上看得见的东西"——地面颜色、搜刮点、刷怪数量、玩家落点。
// 规矩：只改场景，不碰规则与存档；规则在 Sim/Region，数据在 regions.json。
// 一功能一文件：换区域这件事的表现层全部集中在这里。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Config;

namespace Game.View
{
    public class RegionWorld : MonoBehaviour
    {
        public static RegionWorld I;

        GameObject _ground;

        void Awake()
        {
            I = this;
        }

        public void RegisterGround(GameObject ground)
        {
            _ground = ground;
        }

        /// 切换/初始化一片区域：清点、换地色、摆搜刮点、设刷怪数、挪玩家
        public void ApplyRegion(RegionDef def, Transform player, bool teleport)
        {
            if (def == null) return;

            ClearSpots();
            PaintGround(def);
            BuildSpots(def);
            ApplyEnemyCounts(def);
            if (teleport) MovePlayer(player, def);
        }

        public void ClearSpots()
        {
            // 先拷贝一份：OnDisable 会自己从 All 里摘，边遍历边摘会崩
            var list = new List<LootSpot>(LootSpot.All);
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null) Destroy(list[i].gameObject);
            LootSpot.All.Clear();
        }

        void PaintGround(RegionDef def)
        {
            if (_ground == null) return;

            // v1.1.1：地面换成顶点色网格后，换区域只按新底色重算顶点色（不换材质）
            if (_ground.GetComponent<MeshFilter>() != null)
            {
                Game.View.Art.GroundMesh.Recolor(_ground, new Color(def.GroundR, def.GroundG, def.GroundB));
                return;
            }

            var r = _ground.GetComponent<Renderer>();
            Game.View.Art.MatLib.Paint(r, new Color(def.GroundR, def.GroundG, def.GroundB));
        }

        public void BuildSpots(RegionDef def)
        {
            if (def == null || def.Spots == null) return;

            for (int i = 0; i < def.Spots.Count; i++)
            {
                var s = def.Spots[i];
                if (s == null || string.IsNullOrEmpty(s.SpotId)) continue;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Spot_" + s.SpotId + "_" + i;
                go.transform.position = new Vector3(s.X, 0.6f, s.Z);
                go.transform.localScale = new Vector3(2f, 1.2f, 2f);

                var r = go.GetComponent<Renderer>();
                Game.View.Art.MatLib.Paint(r, new Color(s.R, s.G, s.B));

                // v0.63：方块变楼——层数按这个点多远定，越高越破
                BuildTower(go.transform, s);

                var spot = go.AddComponent<LootSpot>();
                spot.SpotId = s.SpotId;          // 必须和 loot.json 的 Id 对得上
                spot.DisplayName = s.Name;
            }
        }

        /// v0.63：把一个搜刮点堆成"楼"。只做外壳（楼体 + 门洞 + 楼层线），
        /// 里面逐层逐间的搜刮在 InteriorRules/InteriorSystem 里算，不靠模型。
        void BuildTower(Transform root, Game.Core.Config.RegionSpotDef s)
        {
            int floors = Game.Sim.Loot.InteriorRules.FloorsOf(s.DistanceKm);

            // v0.65：楼不再一个样——按这是哪栋给不同的宽/深/层高
            float w = 2.4f, d = 2.4f, floorH = 2.8f;
            ShapeOf(s.SpotId, out w, out d, out floorH);

            for (int f = 0; f < floors; f++)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Floor_" + f;
                body.transform.SetParent(root, false);
                body.transform.localPosition = new Vector3(0f, 0.5f + f * floorH, 0f);
                body.transform.localScale = new Vector3(w, floorH, d);

                var br = body.GetComponent<Renderer>();
                if (br != null)
                {
                    // 越往上越暗越脏；每层一点色差，别像一整根柱子
                    float k = 0.92f - 0.10f * f;
                    float n = (f % 2 == 0) ? 0f : 0.04f;
                    Game.View.Art.MatLib.Paint(br, new Color(s.R * k + n, s.G * k + n, s.B * k + n));
                }
            }

            // 正面的门（两边留墙，中间一块深色当门）
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "Door";
            door.transform.SetParent(root, false);
            door.transform.localPosition = new Vector3(0f, 0.9f, -d * 0.5f - 0.02f);
            door.transform.localScale = new Vector3(0.9f, 1.8f, 0.08f);
            var dr = door.GetComponent<Renderer>();
            Game.View.Art.MatLib.Paint(dr, new Color(0.12f, 0.11f, 0.10f));

            // 楼顶盖一块，看着像封顶的
            var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "Roof";
            top.transform.SetParent(root, false);
            top.transform.localPosition = new Vector3(0f, 0.5f + floors * floorH, 0f);
            top.transform.localScale = new Vector3(w + 0.3f, 0.24f, d + 0.3f);
            var tr = top.GetComponent<Renderer>();
            Game.View.Art.MatLib.Paint(tr, new Color(s.R * 0.7f, s.G * 0.7f, s.B * 0.7f));
        }


        /// 每栋楼的"个头"：宽 / 深 / 层高（米）。小卖部矮小平房，市政大楼方方正正，仓库又大又高。
        static void ShapeOf(string spotId, out float w, out float d, out float h)
        {
            switch (spotId)
            {
                case "corner_shop":   w = 2.2f; d = 2.2f; h = 2.6f; break;   // 街角小卖部：矮
                case "school":        w = 3.6f; d = 3.0f; h = 2.9f; break;   // 子弟小学：长条
                case "bus_stop":      w = 3.0f; d = 2.6f; h = 2.4f; break;   // 公交调度站：扁
                case "supermarket":   w = 4.2f; d = 3.4f; h = 3.1f; break;   // 超市仓库：大
                case "residential":   w = 2.6f; d = 2.6f; h = 2.8f; break;   // 居民楼：普通
                case "construction":  w = 3.4f; d = 3.0f; h = 2.5f; break;   // 工地车库：矮宽
                case "textile":       w = 4.0f; d = 3.2f; h = 3.0f; break;   // 布厂仓库
                case "danger":        w = 2.0f; d = 2.0f; h = 2.5f; break;   // 病害点：小屋
                case "police":        w = 2.8f; d = 2.8f; h = 2.9f; break;   // 派出所
                case "substation":    w = 3.0f; d = 2.4f; h = 3.2f; break;   // 变电站：高瘦
                case "city_hall":     w = 4.4f; d = 3.6f; h = 3.3f; break;   // 市政大楼：最气派
                case "wharf":         w = 4.6f; d = 3.8f; h = 3.4f; break;   // 码头仓库：最大
                case "hospital":      w = 4.2f; d = 3.4f; h = 3.2f; break;   // 市立医院：高大
                default:              w = 2.4f; d = 2.4f; h = 2.8f; break;
            }
        }

        void ApplyEnemyCounts(RegionDef def)
        {
            var spawner = FindObjectOfType<EnemySpawner>();
            if (spawner == null) return;

            spawner.BaseCount = def.EnemyBaseCount > 0 ? def.EnemyBaseCount : 2;
            spawner.MaxCount = def.EnemyMaxCount > 0 ? def.EnemyMaxCount : spawner.BaseCount;
        }

        void MovePlayer(Transform player, RegionDef def)
        {
            if (player == null) return;

            // CharacterController 开着的时候直接改 position 会被顶回去，先关掉
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = new Vector3(def.SpawnX, 1.05f, def.SpawnZ);
            if (cc != null) cc.enabled = true;
        }
    }
}
