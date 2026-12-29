// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：人口页（第 10 页签）。谁几级、攒了多少经验、什么天赋、学了什么技能、能不能学新的。
// 规矩：只读状态 + 调 LearnSkill，不改任何数据；技能列表与说明来自 growth.json。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;

namespace Game.UI
{
    public static class PeopleView
    {
        const float RowH = 96f;

        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            if (root.LearnFor >= 0) { DrawLearnPanel(root, area, b); return; }

            DrawHeader(area, b);

            Rect list = new Rect(area.x + 10f, area.y + 46f, area.width - 20f, area.height - 56f);
            UiTheme.Fill(list, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(list, UiTheme.Line);

            if (b.Base.Residents.Count == 0)
            {
                UiTheme.Label(new Rect(list.x + 14f, list.y + 14f, list.width - 28f, 20f),
                    "还没有人（据点页可以收编）", 12, UiTheme.Dim);
                return;
            }

            Rect scroll = new Rect(list.x + 8f, list.y + 8f, list.width - 16f, list.height - 16f);
            root.PeopleScroll = GUI.BeginScrollView(scroll, root.PeopleScroll,
                new Rect(0f, 0f, scroll.width - 20f, b.Base.Residents.Count * RowH + 8f));

            float y = 4f;
            for (int i = 0; i < b.Base.Residents.Count; i++)
            {
                DrawRow(root, b, i, new Rect(0f, y, scroll.width - 24f, RowH - 8f));
                y += RowH;
            }

            GUI.EndScrollView();
        }

        static void DrawHeader(Rect area, GameBootstrap b)
        {
            Rect bar = new Rect(area.x + 10f, area.y + 8f, area.width - 20f, 32f);
            UiTheme.Fill(bar, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(bar, UiTheme.Line);

            int points = 0;
            for (int i = 0; i < b.Base.Residents.Count; i++) points += b.Base.Residents[i].SkillPoints;

            UiTheme.Label(new Rect(bar.x + 12f, bar.y + 7f, 320f, 18f),
                "人口 " + b.Base.Residents.Count + " 人　可学技能点 " + points, 13, UiTheme.Accent);

            UiTheme.Label(new Rect(bar.x + 330f, bar.y + 8f, bar.width - 340f, 18f),
                (b.Growth != null ? b.Growth.MaxLevel : 5) + " 级封顶　升 1 级给 1 技能点　最多学 " +
                (b.Growth != null ? b.Growth.MaxLearnedSkills : 2) + " 项　干活每天长经验，待业只长一点", 11, UiTheme.Dim);
        }

        static void DrawRow(UiRoot root, GameBootstrap b, int index, Rect row)
        {
            var r = b.Base.Residents[index];
            var job = b.Colony.JobDef(r.Job);
            string jobName = job != null ? job.Name : r.Job;

            UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
            UiTheme.Frame(row, r.SkillPoints > 0 ? UiTheme.Accent : UiTheme.Line);

            // 第一行：名字 / 岗位 / 等级 / 天赋
            UiTheme.Label(new Rect(row.x + 10f, row.y + 6f, 210f, 20f),
                r.Name + "　" + jobName, 13, UiTheme.Text);

            UiTheme.Label(new Rect(row.x + 220f, row.y + 6f, 90f, 20f),
                "Lv" + r.Level + (b.Growth != null && r.Level >= b.Growth.MaxLevel ? "（满）" : ""), 13, UiTheme.Accent);

            UiTheme.Label(new Rect(row.x + 300f, row.y + 6f, 150f, 20f),
                "天赋 " + b.TraitName(r), 12, UiTheme.Dim);

            // 第二行：经验条
            UiTheme.Label(new Rect(row.x + 10f, row.y + 30f, 60f, 16f), "经验", 11, UiTheme.Dim);
            UiTheme.Bar(new Rect(row.x + 56f, row.y + 33f, 180f, 8f), b.ExpProgress(r), UiTheme.Accent);
            string expText = b.Growth != null && r.Level >= b.Growth.MaxLevel
                ? "已满级"
                : r.Exp + " / " + (b.Growth != null ? b.Growth.ExpNeed(r.Level) : 0);
            UiTheme.Label(new Rect(row.x + 242f, row.y + 28f, 100f, 16f), expText, 11, UiTheme.Dim);

            // 第三行：已学技能 + 钱账
            UiTheme.Label(new Rect(row.x + 10f, row.y + 50f, row.width - 150f, 18f),
                "技能：" + b.LearnedText(r), 11, r.Learned.Count > 0 ? UiTheme.Good : UiTheme.Dim);

            UiTheme.Label(new Rect(row.x + 10f, row.y + 68f, row.width - 150f, 18f),
                b.ResidentMoneyText(r), 11, UiTheme.Dim);

            // v29：人心（0 是谷底，低到 30 明显怠工，12 以下会走人）
            float morale = r.Morale < 0f ? (b.Morale != null ? b.Morale.Start : 70f) : r.Morale;
            Color moraleColor = morale < 30f ? UiTheme.Bad : (morale < 60f ? UiTheme.Text : UiTheme.Good);
            float power = b.Morale != null ? b.Morale.PowerOf(morale) : r.MoralePower;
            string moraleText = "人心 " + morale.ToString("0") + "／100（干活 " +
                                (power * 100f).ToString("0") + "%）";
            if (morale < 30f) moraleText += "　心凉了，随时会走";
            UiTheme.Label(new Rect(row.xMax - 330f, row.y + 50f, 220f, 16f), moraleText, 11, moraleColor,
                TextAnchor.MiddleRight);

            // 右侧：学技能
            Rect btn = new Rect(row.xMax - 110f, row.y + 28f, 100f, 34f);
            if (r.SkillPoints > 0)
            {
                if (UiTheme.Button(btn, "学技能（" + r.SkillPoints + "）", new Color(0.20f, 0.28f, 0.24f), 12))
                {
                    root.LearnFor = index;
                }
            }
            else
            {
                UiTheme.Label(btn, "没技能点", 11, UiTheme.Dim, TextAnchor.MiddleCenter);
            }
        }

        // ---------------- 学技能面板 ----------------

        static void DrawLearnPanel(UiRoot root, Rect area, GameBootstrap b)
        {
            if (root.LearnFor >= b.Base.Residents.Count) { root.LearnFor = -1; return; }

            UiTheme.Fill(area, UiTheme.DimBg);

            var r = b.Base.Residents[root.LearnFor];
            var skills = b.Growth != null ? b.Growth.AllSkills : null;

            float w = 560f;
            float h = 120f + (skills != null ? skills.Count : 0) * 62f;
            Rect box = new Rect(area.x + (area.width - w) * 0.5f, area.y + (area.height - h) * 0.5f, w, h);
            UiTheme.Fill(box, UiTheme.Panel);
            UiTheme.Frame(box, UiTheme.Accent);

            UiTheme.Label(new Rect(box.x + 20f, box.y + 12f, box.width - 40f, 22f),
                "给 " + r.Name + " 学技能（Lv" + r.Level + "，剩 " + r.SkillPoints + " 点）", 14, UiTheme.Accent);

            if (skills == null || skills.Count == 0)
            {
                UiTheme.Label(new Rect(box.x + 20f, box.y + 48f, box.width - 40f, 20f),
                    "growth.json 里没有技能", 12, UiTheme.Bad);
            }
            else
            {
                for (int i = 0; i < skills.Count; i++)
                {
                    TraitDef sk = skills[i];
                    bool learned = r.Learned.Contains(sk.Id);
                    bool full = r.Learned.Count >= (b.Growth != null ? b.Growth.MaxLearnedSkills : 2);

                    Rect rowBox = new Rect(box.x + 16f, box.y + 44f + i * 62f, box.width - 32f, 54f);
                    UiTheme.Fill(rowBox, new Color(0.12f, 0.13f, 0.15f, 1f));
                    UiTheme.Frame(rowBox, learned ? new Color(0.24f, 0.34f, 0.26f) : UiTheme.Line);

                    UiTheme.Label(new Rect(rowBox.x + 10f, rowBox.y + 5f, 200f, 20f), sk.Name, 13,
                        learned ? UiTheme.Good : UiTheme.Text);
                    UiTheme.Label(new Rect(rowBox.x + 10f, rowBox.y + 27f, rowBox.width - 130f, 18f), sk.Desc, 11, UiTheme.Dim);

                    if (learned)
                        UiTheme.Label(new Rect(rowBox.xMax - 100f, rowBox.y + 15f, 90f, 20f), "已学", 12,
                            UiTheme.Good, TextAnchor.MiddleCenter);
                    else if (!full && UiTheme.Button(new Rect(rowBox.xMax - 100f, rowBox.y + 13f, 90f, 28f), "学",
                        new Color(0.20f, 0.28f, 0.24f), 12))
                    {
                        if (b.LearnSkill(root.LearnFor, sk.Id)) root.LearnFor = -1;
                    }
                    else if (full)
                        UiTheme.Label(new Rect(rowBox.xMax - 100f, rowBox.y + 15f, 90f, 20f), "学满了", 11,
                            UiTheme.Dim, TextAnchor.MiddleCenter);
                }
            }

            if (UiTheme.Button(new Rect(box.xMax - 76f, box.y + 10f, 56f, 26f), "关", new Color(0.32f, 0.18f, 0.18f), 12))
                root.LearnFor = -1;
        }
    }
}
