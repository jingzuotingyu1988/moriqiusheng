// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：楼内搜刮面板。进门以后就靠它：翻这间 / 上下楼 / 清障 / 出门。
// 规矩：只读 GameBootstrap 的楼内状态，只调它的 EnterInterior 那几个动作。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Sim.Loot;

namespace Game.UI
{
    public static class InteriorView
    {
        public static string LastResult = "";
        public static Vector2 Scroll;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            var m = b.InteriorNow;
            if (m == null)
            {
                UiTheme.Label(new Rect(area.x + 14f, area.y + 12f, area.width - 28f, 20f), "不在楼里", 14, UiTheme.Accent);
                UiTheme.Label(new Rect(area.x + 14f, area.y + 36f, area.width - 28f, 18f),
                    "走到搜刮点旁边按 E 进门。楼有多大有几层，看这个点多远。", 12, UiTheme.Dim);
                if (UiTheme.Button(new Rect(area.x + 14f, area.y + 60f, 90f, 26f), "关掉", new Color(0.28f, 0.28f, 0.30f)))
                    root.ShowInterior = false;
                return;
            }

            // 头：这是哪栋、几层几间
            UiTheme.Label(new Rect(area.x + 14f, area.y + 10f, area.width - 160f, 22f),
                b.DisplayName(m.SpotId) + "　" + m.Floors + " 层 × 每层 " + m.RoomsPerFloor + " 间", 15, UiTheme.Accent);

            // 进度
            int done = m.TotalRooms - m.TotalLeft;
            UiTheme.Label(new Rect(area.x + 14f, area.y + 34f, area.width - 28f, 18f),
                "这栋已翻 " + done + "/" + m.TotalRooms + " 间　现在是 " + m.FloorNow + " 层，这层还剩 " +
                m.LeftOnFloor(m.FloorNow) + " 间　楼外这点还剩 " + b.SpotLeft(m.SpotId) + " 次", 12, UiTheme.Text);

            bool blocked = false;
            for (int i = 0; i < m.Rooms.Count; i++)
                if (m.Rooms[i].Floor == m.FloorNow && m.Rooms[i].Blocked) { blocked = true; break; }
            if (blocked)
                UiTheme.Label(new Rect(area.x + 14f, area.y + 54f, area.width - 28f, 18f),
                    "楼道被杂物堵死了——翻不了这层的门，先清障", 12, new Color(0.92f, 0.55f, 0.35f));

            // 主按钮
            float y = area.y + 80f;
            if (UiTheme.Button(new Rect(area.x + 14f, y, 130f, 30f), "翻这一间（E）", UiTheme.Accent))
                LastResult = b.SearchRoom();

            bool upOk = m.FloorNow < m.Floors;
            bool downOk = m.FloorNow > 1;
            if (UiTheme.Button(new Rect(area.x + 152f, y, 86f, 30f), "上一层", upOk ? new Color(0.24f, 0.32f, 0.26f) : new Color(0.22f, 0.22f, 0.24f)) && upOk)
                LastResult = b.GoFloor(m.FloorNow + 1);
            if (UiTheme.Button(new Rect(area.x + 246f, y, 86f, 30f), "下一层", downOk ? new Color(0.24f, 0.32f, 0.26f) : new Color(0.22f, 0.22f, 0.24f)) && downOk)
                LastResult = b.GoFloor(m.FloorNow - 1);
            if (UiTheme.Button(new Rect(area.x + 340f, y, 86f, 30f), "清障", new Color(0.34f, 0.26f, 0.20f)))
                LastResult = b.ClearBlock();
            if (UiTheme.Button(new Rect(area.xMax - 104f, y, 90f, 30f), "出门", new Color(0.28f, 0.28f, 0.30f)))
            {
                LastResult = b.LeaveInterior();
                root.ShowInterior = false;
            }

            // 楼层一览：每层还剩几间
            y += 40f;
            UiTheme.Label(new Rect(area.x + 14f, y, 200f, 18f), "各层还剩", 12, UiTheme.Dim);
            y += 20f;
            for (int f = m.Floors; f >= 1; f--)
            {
                Rect row = new Rect(area.x + 14f, y, 260f, 22f);
                int left = m.LeftOnFloor(f);
                bool blk = false;
                for (int i = 0; i < m.Rooms.Count; i++)
                    if (m.Rooms[i].Floor == f && m.Rooms[i].Blocked) { blk = true; break; }
                string s = f + " 层：" + (left == 0 ? "翻完了" : "还剩 " + left + " 间");
                if (blk) s += "（堵）";
                if (f == m.FloorNow) s += "　← 你在";
                UiTheme.Label(row, s, 12, f == m.FloorNow ? UiTheme.Accent : UiTheme.Text);
                y += 22f;
            }

            // 最近一次结果
            Rect res = new Rect(area.x + 290f, area.y + 100f, area.width - 310f, 300f);
            UiTheme.Fill(res, new Color(0.10f, 0.11f, 0.10f, 1f));
            UiTheme.Frame(res, UiTheme.Line);
            Scroll = GUI.BeginScrollView(res, Scroll, new Rect(0f, 0f, res.width - 20f, 600f));
            UiTheme.Label(new Rect(10f, 8f, res.width - 30f, 580f), LastResult, 12, UiTheme.Text);
            GUI.EndScrollView();
        }
    }
}
