// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：据点页。区域通关进度、居民名册、书籍进度、收编与睡觉。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Save;

namespace Game.UI
{
    public static class BaseView
    {
        public static void Draw(UiRoot root, Rect area, GameBootstrap b)
        {
            float pad = 14f;
            float colW = (area.width - pad * 3f) * 0.5f;

            Rect left = new Rect(area.x + pad, area.y + pad, colW, area.height - pad * 2f - 148f);
            Rect right = new Rect(left.xMax + pad, left.y, colW, left.height);
            Rect clinic = new Rect(area.x + pad, area.yMax - pad - 142f, area.width - pad * 2f, 62f);
            Rect slots = new Rect(area.x + pad, area.yMax - pad - 74f, area.width - pad * 2f, 26f);
            Rect bottom = new Rect(area.x + pad, area.yMax - pad - 44f, area.width - pad * 2f, 44f);

            DrawProgress(left, b);
            DrawBooks(right, b);
            DrawClinic(clinic, b);
            DrawSlots(slots, b);
            DrawActions(bottom, b);
        }

        static void DrawProgress(Rect r, GameBootstrap b)
        {
            UiTheme.Fill(r, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(r, UiTheme.Line);
            string title = b.CurrentRegion != null ? "区域进度 · " + b.CurrentRegion.Name : "区域进度";
            UiTheme.Label(new Rect(r.x + 14f, r.y + 10f, r.width - 28f, 22f), title, 14, UiTheme.Accent);

            float y = r.y + 42f;
            ProgressRow(r, ref y, "居民", b.Base.Residents.Count, b.RegionNeedResidents);
            ProgressRow(r, ref y, "建筑种类", b.Base.DistinctBuildingTypes, b.RegionNeedBuildingTypes);
            ProgressRow(r, ref y, "存粮天数", b.Colony.FoodDaysLeft(b.Base, b.Bag), b.RegionNeedFoodDays);

            bool cleared = b.IsRegionCleared();
            Rect banner = new Rect(r.x + 14f, r.yMax - 44f, r.width - 28f, 30f);
            UiTheme.Fill(banner, cleared ? new Color(0.16f, 0.30f, 0.18f) : new Color(0.16f, 0.16f, 0.18f));
            UiTheme.Frame(banner, cleared ? UiTheme.Good : UiTheme.Line);
            UiTheme.Label(banner, cleared ? "区域已稳定 —— 下一区域可解锁" : "条件未达成，先把这里守住",
                13, cleared ? UiTheme.Good : UiTheme.Dim, TextAnchor.MiddleCenter);
        }

        static void ProgressRow(Rect r, ref float y, string label, float now, float need)
        {
            float v = need > 0f ? now / need : 1f;
            UiTheme.Label(new Rect(r.x + 14f, y, 120f, 18f), label, 13, UiTheme.Dim);
            UiTheme.Label(new Rect(r.x + 140f, y, 100f, 18f),
                now.ToString("0.#") + " / " + need.ToString("0.#"), 13, UiTheme.Text, TextAnchor.MiddleRight);
            UiTheme.Bar(new Rect(r.x + 14f, y + 20f, r.width - 28f, 8f), v, v >= 1f ? UiTheme.Good : UiTheme.Accent);
            y += 40f;
        }

        static void DrawBooks(Rect r, GameBootstrap b)
        {
            UiTheme.Fill(r, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(r, UiTheme.Line);
            UiTheme.Label(new Rect(r.x + 14f, r.y + 10f, r.width - 28f, 22f), "书籍", 14, UiTheme.Accent);

            float y = r.y + 44f;
            var books = b.BookCfg.Books;
            for (int i = 0; i < books.Count; i++)
            {
                var def = books[i];
                bool unlocked = b.Books.IsUnlocked(def.Id);
                int frag = b.Books.FragmentCount(def.Id);

                UiTheme.Label(new Rect(r.x + 14f, y, r.width - 120f, 20f), "《" + def.Name + "》", 14,
                    unlocked ? UiTheme.Good : UiTheme.Text);

                string state = unlocked
                    ? "已解锁 " + (def.Value > 0 ? "+" : "") + (def.Value * 100f).ToString("0") + "%"
                    : "残页 " + frag + "/" + def.FragmentNeeded;
                UiTheme.Label(new Rect(r.xMax - 150f, y, 136f, 20f), state, 12,
                    unlocked ? UiTheme.Good : UiTheme.Dim, TextAnchor.MiddleRight);

                if (!unlocked)
                    UiTheme.Bar(new Rect(r.x + 14f, y + 22f, r.width - 28f, 6f),
                        def.FragmentNeeded > 0 ? (float)frag / def.FragmentNeeded : 0f, UiTheme.CategoryColor("book"));

                y += 40f;
            }

            // 居民名册（每行：谁 / 干什么 / 一天出多少 / 换岗）
            float ry = y + 10f;
            int idle = b.Colony.IdleCount(b.Base);
            string head = "居民名册（" + b.Base.Residents.Count + " 人";
            if (idle > 0) head += "，待业 " + idle;
            head += "）";
            UiTheme.Label(new Rect(r.x + 14f, ry, r.width - 28f, 20f), head, 14, idle > 0 ? UiTheme.Bad : UiTheme.Accent);
            ry += 22f;

            if (b.Base.Residents.Count == 0)
                UiTheme.Label(new Rect(r.x + 14f, ry, r.width - 28f, 20f), "（还没有人，点下面收编）", 12, UiTheme.Dim);

            for (int i = 0; i < b.Base.Residents.Count && i < 6; i++)
            {
                var res = b.Base.Residents[i];
                var job = b.Colony.JobDef(res.Job);
                string jobName = job != null ? job.Name : res.Job;
                bool isIdle = job == null || job.Id == "idle";

                Rect row = new Rect(r.x + 10f, ry, r.width - 20f, 24f);
                UiTheme.Fill(row, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiTheme.Frame(row, isIdle ? new Color(0.32f, 0.22f, 0.22f) : UiTheme.Line);

                UiTheme.Label(new Rect(row.x + 8f, row.y + 3f, row.width - 66f, 18f),
                    res.Name + "　" + jobName + "　" + b.ResidentOutputText(res) + "　技能 " + (res.Skill * 100f).ToString("0") + "%",
                    12, isIdle ? UiTheme.Bad : UiTheme.Dim);

                if (UiTheme.Button(new Rect(row.xMax - 54f, row.y + 2f, 50f, 20f), "换岗", new Color(0.20f, 0.24f, 0.30f)))
                    b.CycleResidentJob(i);

                ry += 26f;
            }
        }

        /// v38：三个存档槽。每个槽一行：摘要 + 存 + 读
        static void DrawSlots(Rect r, GameBootstrap b)
        {
            float w = (r.width - 8f) / 3f;
            for (int i = 1; i <= SaveSystem.SlotCount; i++)
            {
                Rect cell = new Rect(r.x + (i - 1) * (w + 4f), r.y, w, r.height);
                bool has = b.SlotHasData(i);
                bool cur = b.CurrentSaveSlot == i;
                UiTheme.Fill(cell, new Color(0.11f, 0.12f, 0.14f, 1f));
                UiTheme.Frame(cell, cur ? UiTheme.Accent : UiTheme.Line);

                string txt = "槽" + i + "　" + b.SlotSummary(i);
                UiTheme.Label(new Rect(cell.x + 6f, cell.y + 4f, cell.width - 96f, 18f), txt, 11,
                    has ? UiTheme.Dim : new Color(0.45f, 0.47f, 0.5f));

                if (UiTheme.Button(new Rect(cell.xMax - 88f, cell.y + 2f, 40f, 20f), "存", new Color(0.20f, 0.24f, 0.30f)))
                    ToastLog.Push(b.SaveGame(i) ? ("已存到槽 " + i) : "存档失败");

                if (UiTheme.Button(new Rect(cell.xMax - 44f, cell.y + 2f, 40f, 20f), "读", new Color(0.24f, 0.20f, 0.20f)))
                {
                    if (!has) ToastLog.Push("槽 " + i + " 是空的");
                    else { b.LoadGame(i); ToastLog.Push("已读槽 " + i); }
                }
            }
        }

        /// v0.62：诊所——花真钱治伤（挂号 50 + 处置费），比夹板吃药强
        static void DrawClinic(Rect r, GameBootstrap b)
        {
            UiTheme.Fill(r, new Color(0.09f, 0.10f, 0.12f, 1f));
            UiTheme.Frame(r, UiTheme.Line);

            if (!b.ClinicOpen())
            {
                UiTheme.Label(new Rect(r.x + 10f, r.y + 12f, r.width - 20f, 20f),
                    "诊所：还没建（建造页有「诊所」：铁件×3、布×4、电路板×1、药片×2）", 12, UiTheme.Dim);
                return;
            }

            UiTheme.Label(new Rect(r.x + 10f, r.y + 12f, 96f, 20f), "诊所", 13, UiTheme.Accent);

            string[] kinds = { "dressing", "antibiotic", "boneset", "ward" };
            float x = r.x + 60f;
            for (int i = 0; i < kinds.Length; i++)
            {
                string k = kinds[i];
                bool need = Game.Sim.Survival.ClinicRules.Needed(k, b.Player.Wound, b.Player.Infection,
                                                                b.Player.Fracture, b.Player.Fever);
                bool ok = b.CanClinicTreat(k);
                string label = Game.Sim.Survival.ClinicRules.NameOf(k) + " " + Game.Sim.Survival.ClinicRules.FeeOf(k) + "元";
                Color c = ok ? new Color(0.20f, 0.30f, 0.26f)
                             : (need ? new Color(0.28f, 0.20f, 0.20f) : new Color(0.17f, 0.18f, 0.20f));
                Rect btn = new Rect(x, r.y + 8f, 132f, 26f);
                if (UiTheme.Button(btn, label, c, 11))
                    ToastLog.Push(b.ClinicTreat(k));
                x += 138f;
            }

            if (x + 120f < r.xMax)
                UiTheme.Label(new Rect(x + 6f, r.y + 12f, r.xMax - x - 12f, 20f),
                    "带伤点了才治；钱不够会说明", 11, UiTheme.Dim);

            // v0.64：分诊一句话——小伤别往诊所跑，研究了四条"非去不可"
            bool urgent = b.ClinicUrgent();
            string advice = b.ClinicAdvice();
            if (!string.IsNullOrEmpty(advice))
            {
                UiTheme.Label(new Rect(r.x + 10f, r.y + 38f, r.width - 20f, 20f),
                    (urgent ? "【必须去】" : "【分诊】") + advice, 11,
                    urgent ? UiTheme.Bad : UiTheme.Dim);
            }
        }

        static void DrawActions(Rect r, GameBootstrap b)
        {
            if (UiTheme.Button(new Rect(r.x, r.y, 150f, r.height), "收编一名居民", new Color(0.20f, 0.28f, 0.22f)))
            {
                if (b.RecruitResident() == null) ToastLog.Push("收编失败");
            }

            if (UiTheme.Button(new Rect(r.x + 158f, r.y, 132f, r.height), "睡到明早", new Color(0.22f, 0.22f, 0.30f)))
            {
                b.Sleep();
                ToastLog.Push("睡到第 " + b.Clock.Day + " 天 " + b.Clock.HourOfDay.ToString("0") + " 点");
            }

            if (UiTheme.Button(new Rect(r.x + 298f, r.y, 132f, r.height), "等到天黑", new Color(0.20f, 0.20f, 0.26f)))
            {
                b.WaitUntilNight();
                ToastLog.Push("天黑了（第 " + b.Clock.Day + " 天）");
            }

            // v0.59：腿断了在这儿上夹板（木料 2 + 布 1）
            if (b.Player != null && b.Player.Fracture > 0.5f)
            {
                if (UiTheme.Button(new Rect(r.x + 448f, r.y, 150f, r.height),
                        "上夹板（骨折 " + b.Player.Fracture.ToString("0") + "）", new Color(0.30f, 0.22f, 0.18f)))
                    ToastLog.Push(b.SplintPlayer());
                UiTheme.Label(new Rect(r.x + 606f, r.y + 12f, r.width - 618f, 20f),
                    "木料×2、布×1", 12, UiTheme.Dim);
            }
            else
            {
                UiTheme.Label(new Rect(r.x + 448f, r.y + 12f, r.width - 460f, 20f),
                    "存档在下面三个槽里选", 12, UiTheme.Dim);
            }
        }
    }
}
