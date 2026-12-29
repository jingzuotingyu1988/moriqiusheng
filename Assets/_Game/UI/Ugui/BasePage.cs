// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.69 UGUI 据点页）
// 职责：手机版据点——区域进度、书籍、居民名册、诊所、存档、底部动作条。
// 规矩：只读状态 + 调 b 的公开动作；一个按钮高度不低于 64（触摸友好）。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Save;
using Game.UI.Ugui;

namespace Game.UI
{
    public class BasePage : MobilePage
    {
        const float ActionBarH = 148f;

        RectTransform _list;
        bool _waitPick;   // v0.78：等待小时选择条开着没

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_b.Base.Buildings.Count).Append('|').Append(_b.Base.Residents.Count).Append('|')
              .Append(_b.Colony.FoodDaysLeft(_b.Base, _b.Bag).ToString("0.0")).Append('|')
              .Append(_b.Player != null ? _b.Player.Wound.ToString("0") + _b.Player.Infection.ToString("0") + _b.Player.Fracture.ToString("0") : "").Append('|')
              .Append(_b.CanSleep() ? '1' : '0').Append('|')
              .Append(_waitPick ? '1' : '0').Append('|')
              .Append(_b.Base.HomeSet ? '1' : '0').Append(_b.Base.HomeCandidateId).Append(_b.Base.HomeFloor).Append(_b.Base.HomeRoom).Append('|')
              .Append(_b.Base.HomeDoorTier).Append(_b.Base.HomeDoorStyle).Append(',')
              .Append(_b.Base.HomeWindowTier).Append(_b.Base.HomeWindowStyle).Append(',')
              .Append(_b.Base.HomeFloorTier).Append(_b.Base.HomeFloorStyle).Append(',')
              .Append(_b.Base.HomeLightTier).Append(_b.Base.HomeLightStyle).Append(',')
              .Append(_b.Base.HomeBedTier).Append(_b.Base.HomeBedStyle).Append(',')
              .Append(_b.Base.HomeRepairPart).Append(_b.Base.HomeRepairTier).Append(_b.Base.HomeRepairStyle)
              .Append(_b.Base.HomeRepairRemaining.ToString("0.0")).Append('|')
              .Append(_b.CanSleepInHome() ? '1' : '0').Append(_b.WarehouseCapacity.ToString("0")).Append('|')
              .Append(_b.Base.HomeTypeId);
            for (int i = 0; i < _b.Base.Residents.Count; i++)
                sb.Append(_b.Base.Residents[i].Job).Append(_b.Base.Residents[i].Tier).Append(',');
            for (int i = 0; i < _b.BookCfg.Books.Count; i++)
                sb.Append(_b.Books.IsUnlocked(_b.BookCfg.Books[i].Id) ? '1' : '0');
            for (int i = 1; i <= Game.Core.Save.SaveSystem.SlotCount; i++)
                sb.Append(_b.SlotSummary(i)).Append(';');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            ScrollRect sr;
            var frame = UiKit.Box(_body, "ScrollFrame", new Color(0.07f, 0.08f, 0.09f, 1f));
            UiKit.At(frame.rectTransform, 12f, 8f, W - 24f, H - ActionBarH - 16f);

            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 8f, 8f, W - 40f, H - ActionBarH - 32f);
            _list = content;

            CardProgress();
            CardHome();
            CardBooks();
            CardResidents();
            CardClinic();
            CardSlots();

            ActionBar();
            WaitPicker();
        }

        // ---------------- 卡片基础 ----------------

        Transform Card(string title, Color? accent = null)
        {
            var box = UiKit.Box(_list, "Card_" + title, new Color(0.11f, 0.12f, 0.14f, 1f));

            var vlg = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var head = Txt(box.transform, title, 26, accent ?? UiTheme.Accent);
            var hle = head.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = 34f;
            hle.preferredHeight = 34f;

            return box.transform;
        }

        static void Line(Transform parent, string text, int size, Color color, float height)
        {
            var t = UiKit.Label(parent, "Line", text, size, color);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
        }

        /// <summary>一行：左文 + 右按钮（按钮宽 w）。</summary>
        Button LineBtn(Transform parent, string text, string btnText, Color btnColor, UnityEngine.Events.UnityAction onClick, float height = 68f)
        {
            var row = UiKit.Node("RowBtn", parent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var t = Txt(row, text, 22, UiTheme.Text);
            UiKit.At(t.rectTransform, 4f, 4f, W - 260f, height - 8f);

            var btn = Btn(row, btnText, btnColor, onClick, 22);
            UiKit.At(btn.GetComponent<RectTransform>(), W - 250f, 4f, 170f, height - 8f);
            return btn;
        }

        /// <summary>v1.2.8 K4：写明家的位置（出生点方向 + 距离），提示自己走过去。</summary>
        string HomeLocationSummary()
        {
            const string fallback = "位置：跟着屏幕上方「回家」箭头走就能到";
            if (_b == null || _b.Base == null || !_b.Base.HomeSet) return fallback;
            if (!HomeGuideBar.TryTarget(_b, out string name, out Vector3 target)) return fallback;
            float dist = Mathf.Sqrt(target.x * target.x + target.z * target.z);
            string region = _b.CurrentRegion != null ? _b.CurrentRegion.Name + " · " : "";
            return "位置：" + region + "「" + name + "」在出生点" + DirName(target.x, target.z)
                + "约 " + Mathf.RoundToInt(dist) + " 米处";
        }

        static string DirName(float dx, float dz)
        {
            string ns = dz > 2f ? "北" : (dz < -2f ? "南" : "");
            string ew = dx > 2f ? "东" : (dx < -2f ? "西" : "");
            if (ns == "" && ew == "") return "附近";
            if (ns != "" && ew == "") return ns + "侧";
            if (ew != "" && ns == "") return ew + "侧";
            return ew + ns + "方向";
        }

        // ---------------- 区域进度 ----------------

        void CardProgress()
        {
            string title = _b.CurrentRegion != null ? "区域进度 · " + _b.CurrentRegion.Name : "区域进度";
            var card = Card(title);

            Progress(card, "居民", _b.Base.Residents.Count, _b.RegionNeedResidents, 0f, UiTheme.Accent);
            Progress(card, "建筑种类", _b.Base.DistinctBuildingTypes, _b.RegionNeedBuildingTypes, 0f, UiTheme.Accent);
            Progress(card, "存粮天数", _b.Colony.FoodDaysLeft(_b.Base, _b.Bag), _b.RegionNeedFoodDays, 0f, UiTheme.Accent);

            bool cleared = _b.IsRegionCleared();
            Line(card, cleared ? "区域已稳定 —— 下一区域可解锁" : "条件未达成，先把这里守住", 22,
                cleared ? UiTheme.Good : UiTheme.Dim, 32f);
        }

        // ---------------- 前期占楼的家 ----------------

        void CardHome()
        {
            var card = Card("我的家");
            if (_b.Base != null && _b.Base.HomeSet)
            {
                Line(card, _b.HomeSummary(), 22, UiTheme.Good, 34f);
                Line(card, HomeLocationSummary(), 20, UiTheme.Text, 30f);
                Line(card, "走过去：收起面板后跟着屏幕上方「回家」箭头走，到了就是家（不传送）", 20, UiTheme.Dim, 30f);
                Line(card, _b.HomeRoomSummary(), 20, UiTheme.Text, 30f);
                Line(card, _b.HomeRepairSummary(), 20, UiTheme.Text, 30f);
                LineBtn(card, "修门、窗、墙与地板、电灯、床：材料 / 耗时 / 外观各不同，床还加睡觉恢复", "去修楼",
                    new Color(0.30f, 0.26f, 0.20f, 1f),
                    delegate { HomeRepairPage.Show(); });

                bool canHomeSleep = _b.CanSleepInHome();
                LineBtn(card, "房内床铺：睡到明早，回点体力", canHomeSleep ? "回房睡到明早" : "还不能睡",
                    canHomeSleep ? new Color(0.22f, 0.22f, 0.32f, 1f) : new Color(0.20f, 0.20f, 0.22f, 1f),
                    delegate
                    {
                        if (!_b.SleepInHome()) { MarkDirty(); return; }
                        ToastLog.Push("睡到第 " + _b.Clock.Day + " 天 " + _b.Clock.HourOfDay.ToString("0") + " 点");
                        MarkDirty();
                    });

                LineBtn(card, "煤气炉做饭：木板×1 → 罐头×1", "做 1 份罐头",
                    new Color(0.30f, 0.24f, 0.18f, 1f),
                    delegate
                    {
                        ToastLog.Push(_b.CookInHome());
                        MarkDirty();
                    });

                LineBtn(card, "房内储物：自带 25 公斤 / 40 升 / 12 格，仓库合计 "
                    + _b.WarehouseCapacity.ToString("0") + " 公斤", "打开房内仓库",
                    new Color(0.20f, 0.28f, 0.36f, 1f),
                    delegate
                    {
                        if (_root != null) { _root.Tab = 5; _root.PanelOpen = true; }
                        MarkDirty();
                    });

                // v1.2.5 G2：后期自选家类型再建（只能建一次）
                string builtHome = _b.HomeBuiltSummary();
                Line(card, string.IsNullOrEmpty(builtHome)
                    ? "后期自建家：公寓 / 仓库 / 医院 / 加油站 / 地堡"
                    : builtHome + "（查看效果）", 20,
                    string.IsNullOrEmpty(builtHome) ? UiTheme.Dim : UiTheme.Good, 30f);
                LineBtn(card, "选一种家类型，付建材建成（只能建一次）", string.IsNullOrEmpty(builtHome) ? "自建家" : "看自建家",
                    new Color(0.24f, 0.30f, 0.40f, 1f),
                    delegate { HomeTypePage.Show(); });
                return;
            }

            Line(card, "还没选楼——北岸废城有 3 栋候选楼，各有取舍", 22, UiTheme.Dim, 34f);
            LineBtn(card, "选一栋楼，占一间房当据点", "占楼安家", new Color(0.24f, 0.36f, 0.30f, 1f),
                delegate { HomePickPage.Show(); });
        }

        // ---------------- 书籍 ----------------

        void CardBooks()
        {
            var card = Card("书籍");
            var books = _b.BookCfg.Books;
            if (books.Count == 0) { Line(card, "（没有配置书）", 20, UiTheme.Dim, 30f); return; }

            for (int i = 0; i < books.Count; i++)
            {
                var def = books[i];
                bool unlocked = _b.Books.IsUnlocked(def.Id);
                int frag = _b.Books.FragmentCount(def.Id);

                var row = UiKit.Node("BookRow", card);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 52f;
                le.preferredHeight = 52f;

                var l = Txt(row, "《" + def.Name + "》", 22, unlocked ? UiTheme.Good : UiTheme.Text);
                UiKit.At(l.rectTransform, 4f, 2f, W * 0.45f, 26f);

                string state = unlocked
                    ? "已解锁" + (def.Value != 0 ? "　" + (def.Value * 100f).ToString("0") + "%" : "")
                    : "残页 " + frag + "/" + def.FragmentNeeded;
                var r = Txt(row, state, 20, unlocked ? UiTheme.Good : UiTheme.Dim, TextAnchor.MiddleRight);
                UiKit.At(r.rectTransform, W * 0.45f, 2f, W * 0.5f, 26f);

                if (!unlocked)
                {
                    var track = UiKit.Bar(row, "Bar", UiKit.ColBarBack, UiTheme.CategoryColor("book"));
                    var bg = track.parent as RectTransform;
                    if (bg != null) UiKit.At(bg, 4f, 32f, W - 160f, 10f);
                    UiKit.SetBar(track, def.FragmentNeeded > 0 ? (float)frag / def.FragmentNeeded : 0f);
                }
            }
        }

        // ---------------- 居民名册 ----------------

        void CardResidents()
        {
            int idle = _b.Colony.IdleCount(_b.Base);
            string title = "居民名册（" + _b.Base.Residents.Count + " 人";
            if (idle > 0) title += "，待业 " + idle;
            title += "）";
            var card = Card(title, idle > 0 ? UiTheme.Bad : UiTheme.Accent);

            if (_b.Base.Residents.Count == 0)
            {
                Line(card, "（还没有人，点下面「收编一名居民」）", 20, UiTheme.Dim, 32f);
                return;
            }

            for (int i = 0; i < _b.Base.Residents.Count; i++)
            {
                int idx = i;
                var res = _b.Base.Residents[i];
                var job = _b.Colony.JobDef(res.Job);
                string jobName = job != null ? job.Name : res.Job;
                bool isIdle = job == null || job.Id == "idle";

                string text = res.Name + "　" + jobName + "　" + _b.ResidentOutputText(res)
                            + "　技能 " + (res.Skill * 100f).ToString("0") + "%";

                LineBtn(card, text, isIdle ? "派活" : "换岗",
                    isIdle ? new Color(0.30f, 0.24f, 0.20f, 1f) : new Color(0.20f, 0.24f, 0.30f, 1f),
                    delegate { _b.CycleResidentJob(idx); MarkDirty(); },
                    64f);
            }
        }

        // ---------------- 诊所 ----------------

        void CardClinic()
        {
            var card = Card("诊所");

            if (!_b.ClinicOpen())
            {
                Line(card, "还没建（建造页有「诊所」：铁件×3、布×4、电路板×1、药片×2）", 20, UiTheme.Dim, 32f);
                return;
            }

            string[] kinds = { "dressing", "antibiotic", "boneset", "ward" };
            for (int i = 0; i < kinds.Length; i++)
            {
                string k = kinds[i];
                bool need = Game.Sim.Survival.ClinicRules.Needed(k, _b.Player.Wound, _b.Player.Infection,
                                                                 _b.Player.Fracture, _b.Player.Fever);
                bool ok = _b.CanClinicTreat(k);
                string label = Game.Sim.Survival.ClinicRules.NameOf(k) + "　" + Game.Sim.Survival.ClinicRules.FeeOf(k) + " 元";
                Color c = ok ? new Color(0.20f, 0.34f, 0.26f, 1f)
                             : (need ? new Color(0.30f, 0.20f, 0.20f, 1f) : new Color(0.18f, 0.19f, 0.22f, 1f));

                var btn = Btn(card, label, c, delegate { ToastLog.Push(_b.ClinicTreat(k)); MarkDirty(); }, 22);
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 72f;
                le.preferredHeight = 72f;
            }

            bool urgent = _b.ClinicUrgent();
            string advice = _b.ClinicAdvice();
            if (!string.IsNullOrEmpty(advice))
                Line(card, (urgent ? "【必须去】" : "【分诊】") + advice, 20, urgent ? UiTheme.Bad : UiTheme.Dim, 34f);
        }

        // ---------------- 存档 ----------------

        void CardSlots()
        {
            var card = Card("存档槽（存/读）");
            for (int i = 1; i <= SaveSystem.SlotCount; i++)
            {
                int slot = i;
                bool has = _b.SlotHasData(slot);
                bool cur = _b.CurrentSaveSlot == slot;
                string text = "槽" + slot + (cur ? "（当前）" : "") + "　" + _b.SlotSummary(slot);

                var row = UiKit.Node("Slot" + slot, card);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 72f;
                le.preferredHeight = 72f;

                var t = Txt(row, text, 20, has ? UiTheme.Text : UiTheme.Dim);
                UiKit.At(t.rectTransform, 4f, 4f, W - 380f, 60f);

                var save = Btn(row, "存", new Color(0.20f, 0.24f, 0.30f, 1f), delegate
                {
                    ToastLog.Push(_b.SaveGame(slot) ? ("已存到槽 " + slot) : "存档失败");
                    MarkDirty();
                }, 22);
                UiKit.At(save.GetComponent<RectTransform>(), W - 370f, 4f, 150f, 60f);

                var load = Btn(row, "读", new Color(0.28f, 0.22f, 0.22f, 1f), delegate
                {
                    if (!_b.SlotHasData(slot)) { ToastLog.Push("槽 " + slot + " 是空的"); return; }
                    _b.LoadGame(slot);
                    ToastLog.Push("已读槽 " + slot);
                    MarkDirty();
                }, 22);
                UiKit.At(load.GetComponent<RectTransform>(), W - 210f, 4f, 150f, 60f);
            }
        }

        // ---------------- 底部动作条 ----------------

        void ActionBar()
        {
            var bar = UiKit.Box(_body, "ActionBar", new Color(0.08f, 0.09f, 0.10f, 0.96f));
            UiKit.At(bar.rectTransform, 12f, H - ActionBarH + 4f, W - 24f, ActionBarH - 16f);

            float bw = (W - 40f) / 5f - 8f;   // v0.76：四键改五键（多了"等 2 小时"）

            var recruit = Btn(bar.transform, "收编一名居民", new Color(0.20f, 0.30f, 0.24f, 1f), delegate
            {
                if (_b.RecruitResident() == null) ToastLog.Push("收编失败");
                MarkDirty();
            }, 22);
            UiKit.At(recruit.GetComponent<RectTransform>(), 8f, 6f, bw, ActionBarH - 28f);

            // v0.76：睡觉要条件（回据点 / 有床 / 附近没怪），不满足就灰着，点了说话
            bool canSleep = _b.CanSleep();
            var sleep = Btn(bar.transform, canSleep ? "睡到明早" : "还不能睡",
                canSleep ? new Color(0.22f, 0.22f, 0.32f, 1f) : new Color(0.16f, 0.17f, 0.20f, 1f), delegate
            {
                if (!_b.Sleep()) { MarkDirty(); return; }   // Sleep 自己会说要什么条件
                ToastLog.Push("睡到第 " + _b.Clock.Day + " 天 " + _b.Clock.HourOfDay.ToString("0") + " 点");
                MarkDirty();
            }, 22);
            UiKit.At(sleep.GetComponent<RectTransform>(), 8f + (bw + 8f), 6f, bw, ActionBarH - 28f);

            var night = Btn(bar.transform, "等到天黑", new Color(0.20f, 0.20f, 0.28f, 1f), delegate
            {
                _b.WaitUntilNight();
                ToastLog.Push("天黑了（第 " + _b.Clock.Day + " 天）");
                MarkDirty();
            }, 22);
            UiKit.At(night.GetComponent<RectTransform>(), 8f + (bw + 8f) * 2f, 6f, bw, ActionBarH - 28f);

            // v0.78：点一下先选等多久（1/2/4 小时），别替玩家定死 2 小时
            var wait = Btn(bar.transform, _waitPick ? "选时长…" : "等一会儿",
                _waitPick ? new Color(0.26f, 0.30f, 0.34f, 1f) : new Color(0.18f, 0.21f, 0.24f, 1f), delegate
            {
                _waitPick = !_waitPick;
                MarkDirty();
            }, 22);
            UiKit.At(wait.GetComponent<RectTransform>(), 8f + (bw + 8f) * 3f, 6f, bw, ActionBarH - 28f);

            bool broken = _b.Player != null && _b.Player.Fracture > 0.5f;
            var splint = Btn(bar.transform, broken ? "上夹板（骨折 " + _b.Player.Fracture.ToString("0") + "）" : "夹板（腿没断）",
                broken ? new Color(0.32f, 0.24f, 0.18f, 1f) : new Color(0.18f, 0.19f, 0.22f, 1f),
                delegate
                {
                    if (!broken) { ToastLog.Push("没骨折，不用上夹板"); return; }
                    ToastLog.Push(_b.SplintPlayer());
                    MarkDirty();
                }, 22);
            UiKit.At(splint.GetComponent<RectTransform>(), 8f + (bw + 8f) * 4f, 6f, bw, ActionBarH - 28f);
        }

        /// v0.78：底栏上方那条"等 1 / 2 / 4 小时"
        void WaitPicker()
        {
            if (!_waitPick) return;

            var pick = UiKit.Box(_body, "WaitPick", new Color(0.10f, 0.11f, 0.13f, 0.98f));
            UiKit.At(pick.rectTransform, 12f, H - ActionBarH - 112f, W - 24f, 104f);

            float bw = (W - 48f) / 4f - 8f;
            for (int i = 0; i < Game.Sim.Time.WaitStep.Hours.Length; i++)
            {
                int h = Game.Sim.Time.WaitStep.Hours[i];
                var btn = Btn(pick.transform, Game.Sim.Time.WaitStep.Label(h),
                    new Color(0.20f, 0.24f, 0.30f, 1f), delegate
                    {
                        _b.WaitHours(h);
                        _waitPick = false;
                        MarkDirty();
                    }, 22);
                UiKit.At(btn.GetComponent<RectTransform>(), 12f + (bw + 8f) * i, 8f, bw, 88f);
            }

            var cancel = Btn(pick.transform, "算了", new Color(0.17f, 0.17f, 0.19f, 1f), delegate
            {
                _waitPick = false;
                MarkDirty();
            }, 22);
            UiKit.At(cancel.GetComponent<RectTransform>(), 12f + (bw + 8f) * 3f, 8f, bw, 88f);
        }
    }
}
