// ============================================================
// 【域】UI   【锁】新建区，未锁定（v0.72 UGUI 人口页）
// 职责：谁几级、多少经验、什么天赋、学了什么、人心如何；有技能点就开「学技能」弹层。
// 规矩：只读状态 + 调 b.LearnSkill，不改任何数据。
// ============================================================
using UnityEngine;
using UnityEngine.UI;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.UI.Ugui;
using Game.Sim.People;

namespace Game.UI
{
    public class PeoplePage : MobilePage
    {
        const float HeadH = 76f;
        const float RowH = 466f;

        protected override string Signature()
        {
            if (_b == null) return "";
            var sb = new System.Text.StringBuilder();
            sb.Append(_root != null ? _root.LearnFor : -1).Append('|');
            var res = _b.Base.Residents;
            for (int i = 0; i < res.Count; i++)
                sb.Append(res[i].Name).Append(res[i].Job).Append(res[i].Level).Append(res[i].Exp)
                  .Append(res[i].SkillPoints).Append(res[i].Learned.Count).Append((int)res[i].Morale)
                  .Append((int)res[i].Fatigue).Append(res[i].RestDays).Append(res[i].LastRaiseDay)
                  .Append(res[i].IsMayor ? 'M' : '-').Append(',');
            return sb.ToString();
        }

        protected override void Rebuild()
        {
            Clear();
            if (_b == null) return;

            if (_root != null && _root.LearnFor >= 0)
            {
                if (_root.LearnFor >= _b.Base.Residents.Count) { _root.LearnFor = -1; }
                else { DrawLearnPanel(); return; }
            }

            var bar = UiKit.Box(_body, "Head", new Color(0.09f, 0.10f, 0.12f, 1f));
            UiKit.At(bar.rectTransform, 12f, 8f, W - 24f, HeadH - 16f);

            int points = 0;
            for (int i = 0; i < _b.Base.Residents.Count; i++) points += _b.Base.Residents[i].SkillPoints;

            var t = Txt(bar.transform, "人口 " + _b.Base.Residents.Count + " 人　可学技能点 " + points, 28, UiTheme.Accent);
            UiKit.At(t.rectTransform, 18f, 8f, W * 0.5f, 44f);

            if (_b.Growth != null)
            {
                var sub = Txt(bar.transform, _b.Growth.MaxLevel + " 级封顶　升 1 级给 1 点　最多学 "
                    + _b.Growth.MaxLearnedSkills + " 项", 20, UiTheme.Dim, TextAnchor.MiddleRight);
                UiKit.At(sub.rectTransform, W * 0.42f, 8f, W * 0.58f - 30f, 44f);
            }

            var frame = UiKit.Box(_body, "ListFrame", new Color(0.08f, 0.09f, 0.10f, 1f));
            UiKit.At(frame.rectTransform, 12f, HeadH, W - 24f, H - HeadH - 12f);

            ScrollRect sr;
            var content = UiKit.ScrollList(frame.transform, "List", out sr, true);
            var vp = content.parent as RectTransform;
            if (vp != null) UiKit.At(vp, 10f, 8f, W - 44f, H - HeadH - 28f);

            if (_b.Base.Residents.Count == 0)
            {
                var e = Txt(content, "还没有人（据点页可以收编）", 24, UiTheme.Dim);
                var le0 = e.gameObject.AddComponent<LayoutElement>();
                le0.minHeight = 60f; le0.preferredHeight = 60f;
                return;
            }

            for (int i = 0; i < _b.Base.Residents.Count; i++) DrawRow(content, i);
        }

        void DrawRow(RectTransform parent, int index)
        {
            var r = _b.Base.Residents[index];
            var job = _b.Colony.JobDef(r.Job);
            string jobName = job != null ? job.Name : r.Job;

            var row = UiKit.Box(parent, "P" + index, new Color(0.12f, 0.13f, 0.15f, 1f));
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = RowH; le.preferredHeight = RowH;

            float w = W - 44f;

            var n = Txt(row.transform, r.Name + "　" + jobName + (r.IsMayor ? "　【区长】" : ""), 28,
                r.IsMayor ? UiTheme.Good : UiTheme.Text);
            UiKit.At(n.rectTransform, 16f, 10f, w * 0.45f, 40f);

            var lv = Txt(row.transform, "Lv" + r.Level + (_b.Growth != null && r.Level >= _b.Growth.MaxLevel ? "（满）" : ""),
                26, UiTheme.Accent);
            UiKit.At(lv.rectTransform, 16f + w * 0.45f, 10f, 140f, 40f);

            var trait = Txt(row.transform, "天赋 " + _b.TraitName(r), 22, UiTheme.Dim);
            UiKit.At(trait.rectTransform, 16f + w * 0.45f + 150f, 10f, w * 0.55f - 380f, 40f);

            // 经验条
            var expLab = Txt(row.transform, "经验", 22, UiTheme.Dim);
            UiKit.At(expLab.rectTransform, 16f, 58f, 70f, 32f);

            var fill = UiKit.Bar(row.transform, "ExpBar", UiKit.ColBarBack, UiTheme.Accent);
            UiKit.At(fill.parent as RectTransform, 90f, 66f, 380f, 16f);
            UiKit.SetBar(fill, _b.ExpProgress(r));

            string expText = _b.Growth != null && r.Level >= _b.Growth.MaxLevel
                ? "已满级" : r.Exp + " / " + (_b.Growth != null ? _b.Growth.ExpNeed(r.Level) : 0);
            var expV = Txt(row.transform, expText, 22, UiTheme.Dim);
            UiKit.At(expV.rectTransform, 486f, 58f, 200f, 32f);

            var skills = Txt(row.transform, "技能：" + _b.LearnedText(r), 22,
                r.Learned.Count > 0 ? UiTheme.Good : UiTheme.Dim);
            UiKit.At(skills.rectTransform, 16f, 98f, w - 320f, 34f);

            var money = Txt(row.transform, _b.ResidentMoneyText(r), 22, UiTheme.Dim);
            UiKit.At(money.rectTransform, 16f, 136f, w - 320f, 34f);

            float morale = r.Morale < 0f ? (_b.Morale != null ? _b.Morale.Start : 70f) : r.Morale;
            float power = _b.Morale != null ? _b.Morale.PowerOf(morale) : r.MoralePower;
            string moraleText = "人心 " + morale.ToString("0") + "／100（干活 " + (power * 100f).ToString("0") + "%）"
                              + (morale < 30f ? "　心凉了，随时会走" : "");
            var mo = Txt(row.transform, moraleText, 22,
                morale < 30f ? UiTheme.Bad : (morale < 60f ? UiTheme.Text : UiTheme.Good));
            UiKit.At(mo.rectTransform, 16f, 174f, w - 40f, 34f);

            // ---- v1.0.5：疲劳（这一行 1.0.4 就该有了，拖到这版补上）----
            float fat = r.Fatigue < 0f ? 0f : r.Fatigue;
            float eff = _b.Fatigue != null ? _b.Fatigue.EffFactor(r) : 1f;
            string fatText = "疲劳 " + (int)fat + "／100（产出 " + (eff * 100f).ToString("0") + "%）";
            if (r.RestDays > 0) fatText += "　放假中（还 " + r.RestDays + " 天）";
            var ft = Txt(row.transform, fatText, 22,
                fat >= 90f ? UiTheme.Bad : (fat >= 60f ? UiTheme.Text : UiTheme.Good));
            UiKit.At(ft.rectTransform, 16f, 210f, w - 40f, 34f);

            // ---- v1.0.5：安抚三档 ----
            float bw = (w - 40f - 16f) / 3f;
            int ci = index;

            if (r.RestDays > 0)
            {
                var l1 = Txt(row.transform, "放假中", 24, UiTheme.Dim, TextAnchor.MiddleCenter);
                UiKit.At(l1.rectTransform, 16f, 254f, bw, 88f);
            }
            else
            {
                var b1 = Btn(row.transform, "放假 1 天", new Color(0.20f, 0.28f, 0.36f, 1f), delegate
                {
                    var one = ci < _b.Base.Residents.Count ? _b.Base.Residents[ci] : null;
                    var cr = _b.Comfort != null ? _b.Comfort.Rest(one) : ComfortResult.Fail("安抚系统没起来");
                    ToastLog.Push(cr.Ok ? cr.Line : cr.Why);
                    MarkDirty();
                }, 24);
                UiKit.At(b1.GetComponent<RectTransform>(), 16f, 254f, bw, 88f);
            }

            int mealCost = _b.ComfortCfg != null ? _b.ComfortCfg.MealCost : 2;
            var b2 = Btn(row.transform, "加餐（粮" + mealCost + "）", new Color(0.26f, 0.30f, 0.20f, 1f), delegate
            {
                var one = ci < _b.Base.Residents.Count ? _b.Base.Residents[ci] : null;
                var cr = _b.Comfort != null ? _b.Comfort.Meal(one, _b.Warehouse) : ComfortResult.Fail("安抚系统没起来");
                ToastLog.Push(cr.Ok ? cr.Line : cr.Why);
                MarkDirty();
            }, 24);
            UiKit.At(b2.GetComponent<RectTransform>(), 16f + bw + 8f, 254f, bw, 88f);

            int raiseCost = _b.Comfort != null ? _b.Comfort.RaiseCost(r) : 60;
            var b3 = Btn(row.transform, "加薪（¥" + raiseCost + "）", new Color(0.34f, 0.28f, 0.16f, 1f), delegate
            {
                var one = ci < _b.Base.Residents.Count ? _b.Base.Residents[ci] : null;
                var cr = _b.Comfort != null
                    ? _b.Comfort.Raise(one, _b.Wallet, _b.Clock != null ? _b.Clock.Day : 0)
                    : ComfortResult.Fail("安抚系统没起来");
                ToastLog.Push(cr.Ok ? cr.Line : cr.Why);
                MarkDirty();
            }, 24);
            UiKit.At(b3.GetComponent<RectTransform>(), 16f + (bw + 8f) * 2f, 254f, bw, 88f);

            // ---- v1.0.7：委任区长（同一时间只有一个）----
            bool isMayor = r.IsMayor;
            var b4 = Btn(row.transform, isMayor ? "卸任区长" : "委任区长",
                isMayor ? new Color(0.34f, 0.24f, 0.20f, 1f) : new Color(0.22f, 0.26f, 0.36f, 1f),
                delegate
                {
                    var one = ci < _b.Base.Residents.Count ? _b.Base.Residents[ci] : null;
                    string line = "";
                    bool ok = false;
                    if (_b.MayorSys == null) line = "区长系统没起来";
                    else if (isMayor) ok = _b.MayorSys.Resign(_b.Base, out line);
                    else ok = _b.MayorSys.Appoint(_b.Base, one, out line);
                    ToastLog.Push(string.IsNullOrEmpty(line) ? (ok ? "好了" : "没成") : line);
                    MarkDirty();
                }, 24);
            UiKit.At(b4.GetComponent<RectTransform>(), 16f, 352f, (w - 40f - 8f) * 0.5f, 88f);

            int bonusPct = 0;
            if (_b.MayorCfg != null) bonusPct = (int)(_b.MayorCfg.MoraleBonus + 0.5f);
            var mt = Txt(row.transform, _b.MayorSys != null && _b.MayorSys.HasMayor(_b.Base)
                    ? "区长在任：全营地人心每天 +" + bonusPct + "，他自己更累"
                    : "没有区长：人心少回一档",
                22, _b.MayorSys != null && _b.MayorSys.HasMayor(_b.Base) ? UiTheme.Good : UiTheme.Dim,
                TextAnchor.MiddleRight);
            UiKit.At(mt.rectTransform, 16f + (w - 40f) * 0.5f + 8f, 352f, (w - 40f) * 0.5f, 88f);

            if (r.SkillPoints > 0)
            {
                int idx = index;
                var btn = Btn(row.transform, "学技能（" + r.SkillPoints + "）", new Color(0.22f, 0.32f, 0.28f, 1f),
                    delegate { _root.LearnFor = idx; MarkDirty(); }, 26);
                UiKit.At(btn.GetComponent<RectTransform>(), w - 314f, 20f, 298f, 120f);
            }
            else
            {
                var lab = Txt(row.transform, "没技能点", 24, UiTheme.Dim, TextAnchor.MiddleCenter);
                UiKit.At(lab.rectTransform, w - 314f, 20f, 298f, 120f);
            }
        }

        // ---------------- 学技能弹层 ----------------

        void DrawLearnPanel()
        {
            int idx = _root != null ? _root.LearnFor : -1;
            if (idx < 0 || idx >= _b.Base.Residents.Count) { if (_root != null) _root.LearnFor = -1; return; }

            var dim = UiKit.Box(_body, "Dim", new Color(0f, 0f, 0f, 0.72f));
            dim.raycastTarget = true;
            UiKit.Stretch(dim.rectTransform);

            var r = _b.Base.Residents[idx];
            var skills = _b.Growth != null ? _b.Growth.AllSkills : null;

            float panelW = Mathf.Min(W - 40f, 1200f);
            float panelH = 168f + (skills != null ? skills.Count : 0) * 160f;

            var box = UiKit.Box(_body, "Panel", UiTheme.Panel);
            UiKit.At(box.rectTransform, (W - panelW) * 0.5f, (H - panelH) * 0.5f, panelW, panelH);

            var head = Txt(box.transform, "给 " + r.Name + " 学技能（Lv" + r.Level + "，剩 " + r.SkillPoints + " 点）",
                28, UiTheme.Accent);
            UiKit.At(head.rectTransform, 22f, 14f, panelW - 200f, 44f);

            var close = Btn(box.transform, "关", new Color(0.34f, 0.18f, 0.18f, 1f), delegate
            {
                _root.LearnFor = -1;
                MarkDirty();
            }, 26);
            UiKit.At(close.GetComponent<RectTransform>(), panelW - 140f, 10f, 118f, 112f);

            if (skills == null || skills.Count == 0)
            {
                var e = Txt(box.transform, "growth.json 里没有技能", 24, UiTheme.Bad);
                UiKit.At(e.rectTransform, 22f, 80f, panelW - 44f, 40f);
                return;
            }

            bool full = r.Learned.Count >= (_b.Growth != null ? _b.Growth.MaxLearnedSkills : 2);

            for (int i = 0; i < skills.Count; i++)
            {
                TraitDef sk = skills[i];
                bool learned = r.Learned.Contains(sk.Id);

                var row = UiKit.Box(box.transform, "S" + i, new Color(0.12f, 0.13f, 0.15f, 1f));
                UiKit.At(row.rectTransform, 18f, 128f + i * 160f, panelW - 36f, 144f);

                var n = Txt(row.transform, sk.Name, 26, learned ? UiTheme.Good : UiTheme.Text);
                UiKit.At(n.rectTransform, 16f, 10f, panelW - 400f, 38f);

                var d = Txt(row.transform, sk.Desc, 22, UiTheme.Dim);
                UiKit.At(d.rectTransform, 16f, 52f, panelW - 400f, 76f);

                if (learned)
                {
                    var lab = Txt(row.transform, "已学", 24, UiTheme.Good, TextAnchor.MiddleCenter);
                    UiKit.At(lab.rectTransform, panelW - 340f, 20f, 280f, 112f);
                }
                else if (full)
                {
                    var lab = Txt(row.transform, "学满了", 22, UiTheme.Dim, TextAnchor.MiddleCenter);
                    UiKit.At(lab.rectTransform, panelW - 340f, 20f, 280f, 112f);
                }
                else
                {
                    string sid = sk.Id;
                    var btn = Btn(row.transform, "学", new Color(0.22f, 0.34f, 0.28f, 1f), delegate
                    {
                        if (_b.LearnSkill(idx, sid)) { _root.LearnFor = -1; }
                        MarkDirty();
                    }, 28);
                    UiKit.At(btn.GetComponent<RectTransform>(), panelW - 340f, 20f, 280f, 112f);
                }
            }
        }
    }
}
