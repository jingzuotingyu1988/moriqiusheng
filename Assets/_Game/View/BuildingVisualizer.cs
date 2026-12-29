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

            for (int i = 0; i < b.Base.Buildings.Count; i++)
            {
                var bi = b.Base.Buildings[i];
                Spawn(b, bi.Id, bi.X, bi.Z, bi.Level);
            }

            // v1.1.6：一批建筑摆完做一次静态合批，少发 DrawCall
            if (Root != null) Game.View.Art.Batcher.Combine(Root.gameObject);
        }

        void Clear()
        {
            for (int i = 0; i < _spawned.Count; i++)
                if (_spawned[i] != null) Destroy(_spawned[i]);
            _spawned.Clear();
        }

        void Spawn(GameBootstrap b, string id, float x, float z, int level)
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

            // v1.1.2：不再是一整块方盒——走 BuildingKit 的零件表（墙/屋顶/门窗/破损 + 特征零件）
            var go = Game.View.Art.BuildingKit.Build(Root, id, x, z, sx, sy, sz, level);
            _spawned.Add(go);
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
