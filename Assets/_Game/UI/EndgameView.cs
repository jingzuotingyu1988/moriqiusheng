// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：撤离准备清单 + 通关结算面板（v0.44）。
// 规矩：只读 GameBootstrap 的状态，判定全在 Sim/Plan/EndgameSystem。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Sim.Plan;

namespace Game.UI
{
    public static class EndgameView
    {
        /// 撤离准备清单：八项，绿的能走，红的写清差多少
        public static void DrawPrepare(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, UiTheme.Panel);
            UiTheme.Frame(area, UiTheme.Accent);

            EndgameStatus st = b.EndgameStatusOf();

            UiTheme.Label(new Rect(area.x + 18f, area.y + 12f, 300f, 24f), "撤离准备", 17, UiTheme.Accent);
            UiTheme.Label(new Rect(area.x + 18f, area.y + 12f, area.width - 36f, 24f),
                st.OkCount + "/" + st.Total + (st.Ready ? "　全齐了，可以走" : "　还没齐"),
                13, st.Ready ? UiTheme.Good : UiTheme.Dim, TextAnchor.MiddleRight);

            float y = area.y + 46f;
            for (int i = 0; i < st.Lines.Count; i++)
            {
                var l = st.Lines[i];
                string mark = l.Ok ? "✓ " : "· ";
                string text = mark + l.Name + "　" + l.Have + "　/ 要 " + l.Need;
                UiTheme.Label(new Rect(area.x + 20f, y, area.width - 40f, 16f), text, 12,
                    l.Ok ? UiTheme.Good : UiTheme.Text);
                if (!l.Ok && !string.IsNullOrEmpty(l.Hint))
                    UiTheme.Label(new Rect(area.x + 40f, y + 14f, area.width - 60f, 14f), l.Hint, 11, UiTheme.Dim);

                // v0.51：这一项具体怎么补（产率、工资、卖几件、下一条主线）
                string adv = "";
                bool hasRoom = y + 46f <= area.yMax - 50f;   // 窗口矮的时候别把建议挤到底部按钮上
                if (!l.Ok && hasRoom && b.EndgameAdvice != null)
                    adv = b.EndgameAdvice.Of(l, b.NextGoalTitle(), b.NextGoalHint());
                string worth = "";
                if (!l.Ok && b.EndgameAdvice != null) worth = b.EndgameAdvice.WorthOf(l);
                if (!string.IsNullOrEmpty(adv))
                    UiTheme.Label(new Rect(area.x + 40f, y + 28f, area.width - 60f, 14f), "怎么补：" + adv, 11, UiTheme.Accent);
                if (!string.IsNullOrEmpty(worth))
                    UiTheme.Label(new Rect(area.x + 40f, y + 42f, area.width - 60f, 14f), "值不值：" + worth, 11,
                        worth.StartsWith("亏") || worth.StartsWith("白干") || worth.StartsWith("微亏") ? UiTheme.Bad : UiTheme.Dim);

                y += l.Ok ? 20f : (string.IsNullOrEmpty(worth) ? (string.IsNullOrEmpty(adv) ? 34f : 46f) : 60f);
            }

            // 底部：出发 / 关闭
            float by = area.yMax - 44f;
            bool ready = st.Ready;
            bool old = GUI.enabled;
            GUI.enabled = ready;
            if (UiTheme.Button(new Rect(area.x + 20f, by, 160f, 32f), ready ? "出发（离开这里）" : "条件没齐",
                               ready ? UiTheme.Good : UiTheme.Slot, 14))
            {
                string msg;
                if (!b.TryLeave(out msg)) ToastLog.Push(msg);
                else root.ShowEndgame = false;
            }
            GUI.enabled = old;

            if (UiTheme.Button(new Rect(area.xMax - 120f, by, 100f, 32f), "关闭", UiTheme.Slot, 13))
                root.ShowEndgame = false;

            UiTheme.Label(new Rect(area.x + 190f, by + 6f, area.width - 330f, 20f),
                "走了就通关，之后还能以自由模式继续经营", 11, UiTheme.Dim);
        }

        /// 路上：第 n/4 段，出什么事，两个选择（代价拿不出来就点不动）
        public static void DrawRoad(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, new Color(0.06f, 0.07f, 0.08f, 0.99f));
            UiTheme.Frame(area, UiTheme.Accent, 2f);

            var rs = b.RoadState;
            var leg = b.RoadCurrentEvent();
            if (leg == null) { if (UiTheme.Button(new Rect(area.x + area.width * 0.5f - 60f, area.y + area.height * 0.5f, 120f, 32f), "关闭", UiTheme.Slot)) b.CloseRoadPanel(); return; }

            float w = area.width;
            UiTheme.Label(new Rect(area.x, area.y + 24f, w, 26f),
                "第 " + (rs.Leg + 1) + " / " + b.Road.LegCount + " 段 · " + b.RoadLegName(), 16, UiTheme.Accent, TextAnchor.MiddleCenter);
            UiTheme.Label(new Rect(area.x, area.y + 56f, w, 30f), leg.Title, 24, UiTheme.Text, TextAnchor.MiddleCenter);
            UiTheme.Label(new Rect(area.x + 60f, area.y + 96f, w - 120f, 60f), leg.Text, 14, UiTheme.Dim, TextAnchor.MiddleCenter);

            // 上一段的结果（刚过的那段说了什么）
            if (b.RoadResult != null && b.RoadResult.Ok && b.RoadResult.TurnedBack == false && !string.IsNullOrEmpty(b.RoadResult.Text))
                UiTheme.Label(new Rect(area.x + 60f, area.y + 166f, w - 120f, 40f), b.RoadResult.Text, 13, UiTheme.Good, TextAnchor.MiddleCenter);

            // v0.47：把"前面硬闯攒下的账"摆在明面上
            string riskLine = "麻烦 " + rs.Trouble + "　车损 " + rs.Wear;
            if (rs.Trouble > 0 || rs.Wear > 0)
                riskLine += "　→ 后面每段失败率 +" + ((rs.Trouble * 3 + rs.Wear * 4)) + "%（都是前面硬闯留下的）";
            UiTheme.Label(new Rect(area.x, area.y + 150f, w, 18f), riskLine, 12,
                (rs.Trouble > 0 || rs.Wear > 0) ? UiTheme.Bad : UiTheme.Dim, TextAnchor.MiddleCenter);

            float y = area.y + 220f;
            for (int i = 0; i < leg.Options.Count; i++)
            {
                var o = leg.Options[i];
                bool can = b.Road.CanAfford(o, b.Wallet, b.Warehouse);
                Rect r = new Rect(area.x + 60f, y, w - 120f, 44f);
                bool old = GUI.enabled;
                GUI.enabled = can;
                // 显示的是"现在这一刻的实际概率"，不是配置里的原始值
                float real = b.Road.EffectiveFailChance(o, rs);
                string label = o.Label;
                if (o.FailChance > 0f)
                {
                    int cut = label.IndexOf("（", System.StringComparison.Ordinal);
                    if (cut > 0) label = label.Substring(0, cut);
                    label = label.Trim() + "　（赌）现在翻车 " + (real * 100f).ToString("0") + "%";
                }
                if (UiTheme.Button(r, label,
                                   can ? (o.FailChance > 0f ? UiTheme.Bad : UiTheme.Slot) : UiTheme.Slot, 15))
                {
                    string msg;
                    if (!b.RoadChoose(i, out msg)) ToastLog.Push(msg);
                }
                GUI.enabled = old;
                y += 56f;
            }

            UiTheme.Label(new Rect(area.x + 60f, area.yMax - 54f, w - 120f, 40f),
                "「赌」的那条一旦翻车就掉头回据点：东西丢一部分、人心往下掉、还得多耽误几天。",
                11, UiTheme.Dim, TextAnchor.MiddleCenter);
        }

        /// 折返结果：说清丢了什么，然后回据点
        public static void DrawRoadBack(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, new Color(0.06f, 0.07f, 0.08f, 0.99f));
            UiTheme.Frame(area, UiTheme.Bad, 2f);

            var r = b.RoadResult;
            float w = area.width;
            UiTheme.Label(new Rect(area.x, area.y + 80f, w, 40f), "掉头回据点", 30, UiTheme.Bad, TextAnchor.MiddleCenter);
            UiTheme.Label(new Rect(area.x + 60f, area.y + 140f, w - 120f, 80f),
                r != null ? r.Text : "路上出了岔子。", 15, UiTheme.Text, TextAnchor.MiddleCenter);

            var rs = b.RoadState;
            if (rs != null)
            {
                string loss = "一共花了 " + rs.LostMoney + " 元　　人心 -" + rs.LostMorale.ToString("0") + "　　耽误 " + rs.DelayDays + " 天";
                UiTheme.Label(new Rect(area.x, area.y + 230f, w, 24f), loss, 13, UiTheme.Dim, TextAnchor.MiddleCenter);
            }
            UiTheme.Label(new Rect(area.x + 60f, area.y + 268f, w - 120f, 60f),
                "人还在，车还在，货和钱少了。回据点补一补，还能再来一次。", 13, UiTheme.Dim, TextAnchor.MiddleCenter);

            if (UiTheme.Button(new Rect(area.x + w * 0.5f - 90f, area.yMax - 70f, 180f, 40f), "回据点", UiTheme.Slot, 15))
                b.CloseRoadPanel();
        }

        /// 结算面板：全屏盖住，一次说完
        public static void DrawEnding(UiRoot root, Rect area, GameBootstrap b)
        {
            UiTheme.Fill(area, new Color(0.06f, 0.07f, 0.08f, 0.99f));
            UiTheme.Frame(area, UiTheme.Accent, 2f);

            EndgameResult r = b.Ending;
            if (r == null) { if (UiTheme.Button(new Rect(area.x + area.width * 0.5f - 60f, area.y + area.height * 0.5f, 120f, 32f), "关闭", UiTheme.Slot)) b.CloseEndingPanel(); return; }

            float w = area.width, cx = area.x + area.width * 0.5f;
            float y = area.y + 40f;

            UiTheme.Label(new Rect(area.x, y, w, 40f), "你走了", 34, UiTheme.Accent, TextAnchor.MiddleCenter);
            y += 56f;
            UiTheme.Label(new Rect(area.x + 40f, y, w - 80f, 60f), r.Text, 15, UiTheme.Text, TextAnchor.MiddleCenter);
            y += 76f;

            string grade = "评级　" + r.Grade;
            Color gc = r.Grade == "S" ? UiTheme.Accent : (r.Grade == "A" ? UiTheme.Good : UiTheme.Text);
            UiTheme.Label(new Rect(area.x, y, w, 42f), grade, 30, gc, TextAnchor.MiddleCenter);
            y += 56f;

            string line1 = "活了 " + r.Day + " 天　　带走 " + r.Residents + " 个人　　人心 " + r.AvgMorale.ToString("0");
            string line2 = "余下 " + r.Cash + " 元　　主线 " + r.GoalsDone + "/" + r.GoalsTotal;
            UiTheme.Label(new Rect(area.x, y, w, 22f), line1, 14, UiTheme.Text, TextAnchor.MiddleCenter);
            UiTheme.Label(new Rect(area.x, y + 26f, w, 22f), line2, 14, UiTheme.Text, TextAnchor.MiddleCenter);
            y += 74f;

            UiTheme.Label(new Rect(area.x + 40f, y, w - 80f, 40f),
                "S：60 天内、带 6 人以上、人心 75+　A：90 天内带 4 人　B：150 天内　C：更久",
                11, UiTheme.Dim, TextAnchor.MiddleCenter);

            if (UiTheme.Button(new Rect(cx - 90f, area.yMax - 56f, 180f, 36f), "继续经营（自由模式）", UiTheme.Slot, 14))
                b.CloseEndingPanel();
        }
    }
}
