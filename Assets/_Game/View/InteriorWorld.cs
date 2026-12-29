// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：楼内那一层长什么样——走廊、房门、柜子、楼梯口、出口，以及进出时的传送。
//       整层生成在地图外面（Anchor 处），野外照旧留着，只是看不见。
// 规矩：坐标全从 Sim/Loot/InteriorRules 取；这里只画方块、摆碰撞、放互动标记。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Sim.Loot;

namespace Game.View
{
    public class InteriorWorld : MonoBehaviour
    {
        public static InteriorWorld I;
        /// 人现在是不是在楼里（光照、HUD 都看这个）
        public static bool Inside;

        [Header("楼内生成在哪个角落（离野外远点，看不见）")]
        public Vector3 Anchor = new Vector3(600f, -300f, 0f);

        [Header("墙的颜色")]
        public Color WallColor = new Color(0.42f, 0.40f, 0.36f);
        public Color FloorColor = new Color(0.28f, 0.27f, 0.25f);
        public Color CabinetColor = new Color(0.34f, 0.26f, 0.18f);

        readonly List<GameObject> _built = new List<GameObject>();
        Game.Sim.Loot.InteriorMap _map;
        Vector3 _returnPos;
        bool _hasReturn;

        void Awake() { I = this; }

        /// 进楼（saveReturn = false 时用在上楼：只在楼内换层，回程点别被室内坐标覆盖）
        public void Enter(Game.Sim.Loot.InteriorMap map, Transform player, bool saveReturn = true)
        {
            _map = map;
            if (saveReturn && player != null) { _returnPos = player.position; _hasReturn = true; }
            Inside = true;
            Game.Core.Events.EventBus.Publish(
                new Game.Core.Events.SfxCueEvent(Game.Core.Audio.SfxId.Door, 0.8f));   // v0.79：推门
            Rebuild();
            MovePlayer(player);
        }

        public void Rebuild()
        {
            Clear();
            if (_map == null) return;

            int rooms = _map.RoomsPerFloor;
            float len = InteriorRules.CorridorLength(rooms);
            float hw = InteriorRules.CorridorHalfWidth;
            float depth = InteriorRules.RoomDepth;

            // 地板（走廊 + 房间一整块）
            Box("Floor", new Vector3(0f, -0.1f, hw * 0.5f), new Vector3(len + 8f, 0.2f, hw * 2f + depth + 1f), FloorColor);
            // 走廊两侧墙：内侧一面通长，外侧一面留门洞（分段）
            Box("WallBack", new Vector3(0f, 1.5f, -hw), new Vector3(len + 8f, 3f, InteriorRules.WallThick), WallColor);
            // 房间后墙（房间那一侧）
            Box("WallRoomBack", new Vector3(0f, 1.5f, hw * 2f + depth), new Vector3(len + 8f, 3f, InteriorRules.WallThick), WallColor);
            // 顶
            Box("Ceil", new Vector3(0f, 3.05f, hw * 0.5f), new Vector3(len + 8f, 0.2f, hw * 2f + depth + 1f), WallColor);

            for (int i = 0; i < rooms; i++)
            {
                float cx = InteriorRules.RoomCenterX(rooms, i);
                // 房间两侧隔墙（把房间一间间隔开）
                Box("WallSide" + i, new Vector3(cx - InteriorRules.RoomSpacing * 0.5f, 1.5f, hw + depth * 0.5f),
                    new Vector3(InteriorRules.WallThick, 3f, depth), WallColor);

                // 走廊侧的门框：门洞左右各一小段墙，中间留 1.2 米
                float gap = 1.2f;
                float segW = (InteriorRules.RoomSpacing - gap) * 0.5f;
                Box("DoorL" + i, new Vector3(cx - gap * 0.5f - segW * 0.5f, 1.5f, hw),
                    new Vector3(segW, 3f, InteriorRules.WallThick), WallColor);
                Box("DoorR" + i, new Vector3(cx + gap * 0.5f + segW * 0.5f, 1.5f, hw),
                    new Vector3(segW, 3f, InteriorRules.WallThick), WallColor);

                // 门板（能开关，挡人）
                var room = _map.Room(_map.FloorNow, i);
                bool searched = room != null && room.Searched;
                var doorGo = Box("Door" + i, new Vector3(cx, 1.05f, hw), new Vector3(gap, 2.1f, 0.12f),
                    searched ? new Color(0.22f, 0.20f, 0.18f) : new Color(0.30f, 0.26f, 0.20f));
                var dp = doorGo.AddComponent<InteriorProp>();
                dp.Kind = "door"; dp.Floor = _map.FloorNow; dp.Index = i;
                dp.DisplayName = (i + 1) + " 号房门";

                // 柜子在房间后墙边
                var cab = Box("Cab" + i, new Vector3(cx, 0.9f, hw + depth - 0.5f), new Vector3(0.9f, 1.8f, 0.6f),
                    searched ? new Color(0.20f, 0.17f, 0.13f) : CabinetColor);
                var cp = cab.AddComponent<InteriorProp>();
                cp.Kind = "cabinet"; cp.Floor = _map.FloorNow; cp.Index = i;
                cp.DisplayName = (i + 1) + " 号房柜子" + (searched ? "（翻过了）" : "");
            }

            // 出口（走廊尽头，回野外）
            var exit = Box("Exit", new Vector3(InteriorRules.ExitX(rooms), 1.05f, 0f),
                new Vector3(1.2f, 2.1f, 0.15f), new Color(0.16f, 0.30f, 0.20f));
            var ep = exit.AddComponent<InteriorProp>();
            ep.Kind = "exit"; ep.Floor = _map.FloorNow; ep.DisplayName = "出口（回野外）";

            // 楼梯（走廊另一头，上下层）
            var stair = Box("Stair", new Vector3(InteriorRules.StairX(rooms), 0.25f, 0f),
                new Vector3(1.6f, 0.5f, 1.6f), new Color(0.30f, 0.30f, 0.34f));
            var sp = stair.AddComponent<InteriorProp>();
            sp.Kind = "stairs"; sp.Floor = _map.FloorNow; sp.DisplayName = "楼梯（上下层）";

            BuildLights(len, hw);
        }

        // v1.1.4：楼内灯光变暗（一盏顶灯微亮）+ 窗外透光（冷色斜光）
        public const float LampIntensity = 0.55f;
        public const float WindowIntensity = 0.35f;
        public static readonly Color LampColor = new Color(0.95f, 0.80f, 0.55f);
        public static readonly Color WindowColor = new Color(0.50f, 0.60f, 0.80f);

        void BuildLights(float len, float hw)
        {
            // 走廊顶灯：暖色，只照亮走廊中间一小片
            var lampGo = new GameObject("Interior_Lamp");
            lampGo.transform.position = Anchor + new Vector3(0f, 2.7f, hw * 0.5f);
            var lamp = lampGo.AddComponent<Light>();
            if (lamp != null)
            {
                lamp.type = LightType.Point;
                lamp.color = LampColor;
                lamp.intensity = LampIntensity;
                lamp.range = len * 0.5f + 6f;
                lamp.shadows = LightShadows.None;
            }
            _built.Add(lampGo);

            // 窗外透光：冷色平行光斜着照进来
            var winGo = new GameObject("Interior_WindowLight");
            winGo.transform.position = Anchor + new Vector3(0f, 2.5f, hw);
            winGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            var win = winGo.AddComponent<Light>();
            if (win != null)
            {
                win.type = LightType.Directional;
                win.color = WindowColor;
                win.intensity = WindowIntensity;
                win.shadows = LightShadows.None;
            }
            _built.Add(winGo);
        }

        /// 意外收场（死在楼里 / 读档）：清场景，不传人、不留回程点
        public void Abort()
        {
            Inside = false;
            Clear();
            _map = null;
            _hasReturn = false;
        }

        public void Leave(Transform player)
        {
            Inside = false;
            Clear();
            _map = null;
            if (player != null && _hasReturn)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.position = _returnPos;
                if (cc != null) cc.enabled = true;
            }
            _hasReturn = false;
        }

        void MovePlayer(Transform player)
        {
            if (player == null) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.position = Anchor + new Vector3(0f, 1.2f, 0f);
            if (cc != null) cc.enabled = true;
        }

        void Clear()
        {
            for (int i = 0; i < _built.Count; i++)
                if (_built[i] != null) Destroy(_built[i]);
            _built.Clear();
            InteriorProp.All.Clear();
        }

        GameObject Box(string name, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Interior_" + name;
            go.transform.position = Anchor + localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            Game.View.Art.MatLib.Paint(r, color);
            _built.Add(go);
            return go;
        }
    }
}
