// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：玩家与世界的互动。目前只有一个动作：靠近搜刮点按 E 搜刮。
// 规矩：这里只负责"触发"，掉落规则全部在 Sim/Loot 域，不许在这里算概率。
// ============================================================
using UnityEngine;
using Game.Control;
using Game.Core.Bootstrap;
using Game.Core.Events;
using Game.Data.Runtime;

namespace Game.View
{
    [RequireComponent(typeof(PlayerMover))]
    public class GameInteractor : MonoBehaviour
    {
        [Header("互动距离（米）")]
        public float Range = 2.5f;

        /// 当前提示条文字，界面层直接读
        public static string Hint = "";

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null) return;

            // v0.66：楼内外的状态要跟数据层一致——死了/读档了就直接收场
            if (b.InteriorAbortPending)
            {
                if (InteriorWorld.I != null) InteriorWorld.I.Abort();
                b.ClearInteriorAbort();
            }
            else if (!b.InInterior && InteriorWorld.Inside)
            {
                if (InteriorWorld.I != null) InteriorWorld.I.Abort();
            }

            if (b.Clock != null && b.Clock.Paused) { Hint = ""; return; }

            DroppedBagVisual.Sync(b);   // v39：地上的包画出来

            // v39：掉在地上的包优先级最高（自己丢的东西比搜刮重要）
            DroppedBag bag = b.NearestBag(transform.position.x, transform.position.z, Range);
            if (bag != null)
            {
                Hint = "按 E 捡回：掉在地上的包（" + bag.TotalItems + " 件，" + bag.Kinds + " 种）";
                if (InputReader.InteractDown)
                {
                    string res = b.PickUpBag(bag.Id);
                    EventBus.Publish(new ToastEvent(res));
                    Debug.Log("[掉包] " + res);
                }
                return;
            }

            // v0.65：人已经在楼里 → 走到柜子/门/楼梯/出口前按 E
            if (InteriorWorld.Inside)
            {
                var prop = NearestProp(2.6f);
                if (prop == null)
                {
                    Hint = "楼内 " + b.InteriorHint() + "　走到柜子前按 E 翻";
                    return;
                }

                Hint = "按 E " + prop.DisplayName;
                if (!InputReader.InteractDown) return;

                string res = "";
                if (prop.Kind == "cabinet")
                {
                    res = b.SearchRoomAt(prop.Floor, prop.Index);
                    if (InteriorWorld.I != null) InteriorWorld.I.Rebuild();   // 翻完柜子变暗、名字改「翻过了」
                }
                else if (prop.Kind == "door")
                {
                    // 开关门：门板侧移 1.2 米就算开了
                    prop.Open = !prop.Open;
                    var t = prop.transform;
                    Vector3 p = t.position;
                    p.x += prop.Open ? -1.2f : 1.2f;
                    t.position = p;
                    var col = prop.GetComponent<Collider>();
                    if (col != null) col.enabled = !prop.Open;
                    res = prop.DisplayName + (prop.Open ? " 推开了" : " 关上了");
                }
                else if (prop.Kind == "stairs")
                {
                    var map = b.InteriorNow;
                    if (map != null)
                    {
                        int target = map.FloorNow < map.Floors ? map.FloorNow + 1 : map.FloorNow - 1;
                        res = b.GoFloor(target);
                        if (b.InteriorNow != null && b.InteriorNow.FloorNow == target && InteriorWorld.I != null)
                        {
                            InteriorWorld.I.Enter(b.InteriorNow, transform, false);   // 换层：回程点不变
                        }
                    }
                }
                else if (prop.Kind == "exit")
                {
                    res = b.LeaveInterior();
                    if (!b.InInterior && InteriorWorld.I != null) InteriorWorld.I.Leave(transform);
                }

                if (!string.IsNullOrEmpty(res))
                {
                    Game.UI.InteriorView.LastResult = res;
                    EventBus.Publish(new ToastEvent(res));
                    Debug.Log("[楼内] " + res);
                }
                return;
            }

            LootSpot nearest = FindNearest();
            if (nearest == null)
            {
                Hint = "";
                return;
            }

            int left = b.SpotLeft(nearest.SpotId);
            Hint = left > 0
                ? "按 E 进楼搜：" + nearest.DisplayName + "（还剩 " + left + " 次）"
                : "这地方翻空了：" + nearest.DisplayName + "（明天回一点）";

            if (InputReader.InteractDown)
            {
                if (left <= 0)
                {
                    EventBus.Publish(new ToastEvent(nearest.DisplayName + " 翻空了，明天再来"));
                    return;
                }
                string res = b.EnterInterior(nearest.SpotId);
                Game.UI.InteriorView.LastResult = res;
                EventBus.Publish(new ToastEvent(nearest.DisplayName + "：" + res));
                Debug.Log("[进门] " + nearest.DisplayName + " -> " + res);

                // v0.65：真的走进楼——把这一层生成出来，人传进去
                if (b.InteriorNow != null && InteriorWorld.I != null)
                    InteriorWorld.I.Enter(b.InteriorNow, transform);
            }
        }

        /// 楼内：找离得最近的柜子/门/楼梯/出口
        InteriorProp NearestProp(float range)
        {
            InteriorProp best = null;
            float bestDist = range;
            var list = InteriorProp.All;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                if (p == null) continue;
                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < bestDist) { bestDist = d; best = p; }
            }
            return best;
        }

        LootSpot FindNearest()
        {
            LootSpot best = null;
            float bestDist = Range;

            var list = LootSpot.All;
            for (int i = 0; i < list.Count; i++)
            {
                LootSpot s = list[i];
                if (s == null) continue;
                float d = Vector3.Distance(transform.position, s.transform.position);
                if (d < bestDist) { bestDist = d; best = s; }
            }
            return best;
        }
    }
}
