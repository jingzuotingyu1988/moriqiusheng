// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：天黑出兵、天亮收兵。出兵数量随天数略涨，永远出在据点外。
// 规矩：只负责"生成/销毁"，不负责扣血（那是 CombatSystem 的事）。
// 说明：这是全游戏第一个"压力源"。没有它，捡垃圾和盖房子都是没有代价的。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Core.Events;

namespace Game.View
{
    public class EnemySpawner : MonoBehaviour
    {
        public Transform Target;

        [Header("第一天几只 / 每几天多一只 / 上限")]
        public int BaseCount = 2;
        public int DaysPerExtra = 3;
        public int MaxCount = 6;

        [Header("刷在离玩家多远（米），必须大于据点半径")]
        public float MinDistance = 15f;
        public float MaxDistance = 24f;

        readonly List<GameObject> _alive = new List<GameObject>();

        /// v0.76：（用位置 + 半径）身边有没有活着的怪。已死的/已销毁的不算。
        bool IsNearAny(Vector3 p, float r)
        {
            float rr = r * r;
            for (int i = 0; i < _alive.Count; i++)
            {
                GameObject g = _alive[i];
                if (g == null) continue;
                if ((g.transform.position - p).sqrMagnitude <= rr) return true;
            }
            return false;
        }
        bool _wasNight;
        bool _inited;

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null || b.EnemyCfg == null) return;

            // v0.76：把"附近有没有活着的怪"交给总装问（睡觉要用）
            b.EnemyNear = IsNearAny;
            if (b.EnemyCfg.Enemies.Count == 0) return;

            bool night = b.Clock.IsNight;

            // 第一次运行就同步状态（读档时可能正好是夜里）
            if (!_inited) { _inited = true; _wasNight = !night; }

            if (night && !_wasNight) SpawnWave(b);
            else if (!night && _wasNight) ClearWave();

            _wasNight = night;
        }

        void SpawnWave(GameBootstrap b)
        {
            if (Target == null || b.Player.IsDead) return;

            int count = BaseCount + (b.Clock.Day - 1) / Mathf.Max(1, DaysPerExtra);
            if (count > MaxCount) count = MaxCount;

            // 有守卫就少来一只（多人叠加，但不会少于 1 只）
            int guards = b.Colony != null ? b.Colony.GuardCount(b.Base) : 0;
            if (guards > 0)
            {
                count -= guards;
                if (count < 1) count = 1;
            }

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = PickSpot(b);
                EnemyDef def = PickDef(b);
                if (def == null) continue;
                _alive.Add(CreateEnemy(def, pos));
            }

            Debug.Log("[威胁] 天黑了，出来 " + _alive.Count + " 只。");
            EventBus.Publish(new ToastEvent("天黑了，外面有东西在动。回据点圈内才安全。"));
        }

        Vector3 PickSpot(GameBootstrap b)
        {
            Vector3 center = Target != null ? Target.position : Vector3.zero;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(MinDistance, MaxDistance);
                float x = center.x + Mathf.Cos(angle) * dist;
                float z = center.z + Mathf.Sin(angle) * dist;

                if (b.IsPointInBase(x, z)) continue;       // 据点里是安全的，绝不出在圈内
                return new Vector3(x, 0f, z);
            }

            // 实在找不到（玩家站在大圈中间），就推到圈外
            float r = b.BaseRadius + MinDistance;
            return new Vector3(b.BaseCenter.x + r, 0f, b.BaseCenter.z);
        }

        EnemyDef PickDef(GameBootstrap b)
        {
            var list = b.EnemyCfg.Enemies;
            float total = 0f;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].Weight > 0f) total += list[i].Weight;

            if (total <= 0f) return list.Count > 0 ? list[0] : null;

            float roll = Random.Range(0f, total);
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                if (def == null || def.Weight <= 0f) continue;
                roll -= def.Weight;
                if (roll <= 0f) return def;
            }
            return list[list.Count - 1];
        }

        GameObject CreateEnemy(EnemyDef def, Vector3 pos)
        {
            var go = new GameObject("Enemy_" + def.Id);
            go.transform.position = pos;
            go.transform.SetParent(transform, true);

            // v0.82：身体交给 CreatureRig 造（头/身/两腿/两臂），这里只给颜色
            Color skin = def != null && def.Id == "runner"
                ? new Color(0.62f, 0.22f, 0.18f)
                : new Color(0.48f, 0.30f, 0.26f);

            var view = go.AddComponent<EnemyView>();
            view.Init(Target, def, skin);
            return go;
        }

        void ClearWave()
        {
            for (int i = 0; i < _alive.Count; i++)
                if (_alive[i] != null) Destroy(_alive[i]);
            _alive.Clear();
            Debug.Log("[威胁] 天亮了，敌人退去。");
        }
    }
}
