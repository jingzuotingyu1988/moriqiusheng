// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：把"据点里建了几座什么"变成场上的实体方块。
// 规矩：只订阅 BaseChangedEvent，不碰任何规则；尺寸从 buildings.json 读，代码里不写死。
// 说明：现在用色块代替模型，等美术做好，只改 Spawn() 里那几行。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Core.Events;

namespace Game.View
{
    public class BuildingVisualizer : MonoBehaviour
    {
        public Transform Root;

        readonly List<GameObject> _spawned = new List<GameObject>();

        void OnEnable() { EventBus.Subscribe<BaseChangedEvent>(OnBaseChanged); }
        void OnDisable() { EventBus.Unsubscribe<BaseChangedEvent>(OnBaseChanged); }

        void OnBaseChanged(BaseChangedEvent e) { Rebuild(); }

        public void Rebuild()
        {
            Clear();

            GameBootstrap b = GameBootstrap.I;
            if (b == null) return;

            // v1.2.2：老模型与贴图立牌分开放——立牌要逐帧转向相机，不能进静态合批
            Transform models = Root;
            Transform sprites = Root;
            if (Root != null)
            {
                var m = new GameObject("BuildingModels");
                m.transform.SetParent(Root, false);
                _spawned.Add(m);
                models = m.transform;

                var s = new GameObject("BuildingSprites");
                s.transform.SetParent(Root, false);
                _spawned.Add(s);
                sprites = s.transform;
            }

            for (int i = 0; i < b.Base.Buildings.Count; i++)
            {
                var bi = b.Base.Buildings[i];
                Spawn(b, bi.Id, bi.X, bi.Z, bi.Level, models, sprites);
            }

            // v1.1.6：一批建筑摆完做一次静态合批，少发 DrawCall（只合老模型）
            if (Root != null) Game.View.Art.Batcher.Combine(models.gameObject);
        }

        void Clear()
        {
            for (int i = 0; i < _spawned.Count; i++)
                if (_spawned[i] != null) Destroy(_spawned[i]);
            _spawned.Clear();
        }

        void Spawn(GameBootstrap b, string id, float x, float z, int level,
                   Transform modelParent, Transform spriteParent)
        {
            BuildingDef def = FindDef(b, id);

            float sx = def != null && def.SizeX > 0f ? def.SizeX : 1f;
            float sy = def != null && def.SizeY > 0f ? def.SizeY : 1f;
            float sz = def != null && def.SizeZ > 0f ? def.SizeZ : 1f;

            // 等级用"变高一点"表示，玩家一眼能看出这座升级过
            if (level > 1)
            {
                float k = 1f + 0.22f * (level - 1);
                sy *= k;
                sx *= 1f + 0.06f * (level - 1);
                sz *= 1f + 0.06f * (level - 1);
            }

            // v1.2.2：有确认建筑/设备贴图就走贴图立牌；没图或贴图缺失照旧走 BuildingKit 老模型
            string spritePath = SpritePathOf(id, level);
            if (!string.IsNullOrEmpty(spritePath) && Resources.Load<Texture2D>(spritePath) != null)
            {
                var spriteGo = SpawnBillboard(id, spritePath, x, z, sx, sy, sz, spriteParent);
                if (spriteParent == null) _spawned.Add(spriteGo);
                return;
            }

            // v1.1.2：不再是一整块方盒——走 BuildingKit 的零件表（墙/屋顶/门窗/破损 + 特征零件）
            var go = Game.View.Art.BuildingKit.Build(modelParent, id, x, z, sx, sy, sz, level);
            if (modelParent == null) _spawned.Add(go);
        }

        /// <summary>有确认贴图的建筑/设备 id + 等级 → Resources 路径（不带扩展名）；没图返回空。</summary>
        public static string SpritePathOf(string id, int level)
        {
            switch (id)
            {
                case "bed": return "Art/Sprites/bed_floor_a";
                case "stove": return level > 1 ? "Art/Sprites/device_stove_fixed" : "Art/Sprites/device_stove_broken";
                case "water_collector": return level > 1 ? "Art/Sprites/device_bucket_fixed" : "Art/Sprites/device_bucket_broken";
                default: return "";
            }
        }

        /// <summary>兼容只问 id 的旧调用（按 1 级算）。</summary>
        public static string SpritePathOf(string id)
        {
            return SpritePathOf(id, 1);
        }

        GameObject SpawnBillboard(string id, string path, float x, float z,
                                  float sx, float sy, float sz, Transform parent)
        {
            var root = new GameObject("Building_" + id);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(x, 0f, z);

            // 碰撞体尺寸与老模型保持一致，挡人范围不变
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(sx, sy, sz);
            box.center = new Vector3(0f, sy * 0.5f, 0f);

            var vis = new GameObject("Billboard");
            vis.SetActive(false);
            vis.transform.SetParent(root.transform, false);
            var billboard = vis.AddComponent<Game.View.Art.BillboardSprite>();
            billboard.Height = Mathf.Max(sy, Mathf.Min(sx, sz));
            billboard.ResourcePath = path;
            vis.SetActive(true);

            // 灶台走了贴图，夜里那盏暖色火光仍保留（与老模型一致）
            if (id == "stove")
                Game.View.Art.Atmosphere.AddWarmLight(root, new Vector3(0f, sy * 0.5f, -sz * 0.75f),
                    Game.View.Art.Atmosphere.FireLightRange, Game.View.Art.Atmosphere.FireLightIntensity);

            root.AddComponent<Game.View.Art.DistanceCull>();
            return root;
        }

        static BuildingDef FindDef(GameBootstrap b, string id)
        {
            var list = b.BuildingCfg.Buildings;
            if (list == null) return null;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].Id == id) return list[i];
            return null;
        }


    }
}
