// ============================================================
// 【域】UI   【锁】L1 未锁定
// 职责：常驻 HUD。左上角生存状态、负重、时间；屏幕中下互动提示。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.View;
using Game.Companion;

namespace Game.UI
{
    public static class HudView
    {
        public static void Draw(GameBootstrap b)
        {
            Rect box = new Rect(12f, 12f, 258f, 300f);
            UiTheme.Fill(box, new Color(0.06f, 0.07f, 0.08f, 0.78f));
            UiTheme.Frame(box, UiTheme.Line);

            UiTheme.Label(new Rect(box.x + 10f, box.y + 6f, 150f, 20f),
                "第 " + b.Clock.Day + " 天", 15, UiTheme.Text);

            string phase = b.Clock.IsNight ? "夜" : "昼";
            Color phaseColor = b.Clock.IsNight ? new Color(0.55f, 0.60f, 0.85f) : UiTheme.Accent;
            UiTheme.Label(new Rect(box.x + 170f, box.y + 6f, 80f, 20f), phase, 15, phaseColor, TextAnchor.MiddleRight);

            DrawStat(box, 1, "血量", b.Player.Health, UiTheme.BarHealth);
            DrawStat(box, 2, "饥饿", b.Player.Hunger, UiTheme.BarHunger);
            DrawStat(box, 3, "口渴", b.Player.Thirst, UiTheme.BarThirst);
            DrawStat(box, 4, "体温", b.Player.Warmth, UiTheme.BarWarmth);
            DrawStat(box, 5, "体力", b.Player.Stamina, UiTheme.BarStamina);

            // 负重
            float weight01 = b.Bag.MaxWeight > 0f ? b.Bag.CurrentWeight / b.Bag.MaxWeight : 0f;
            float wy = box.y + 140f;
            UiTheme.Label(new Rect(box.x + 10f, wy, 46f, 16f), "负重", 12, UiTheme.Dim);
            UiTheme.Bar(new Rect(box.x + 58f, wy + 3f, 130f, 10f), weight01,
                weight01 > 0.9f ? UiTheme.Bad : UiTheme.Good);
            UiTheme.Label(new Rect(box.x + 194f, wy, 56f, 16f),
                b.Bag.CurrentWeight.ToString("0.0") + "/" + b.Bag.MaxWeight.ToString("0"), 11, UiTheme.Dim, TextAnchor.MiddleRight);
            // v0.43：负重下面那行报"还剩多少升、几格"——超体积的时候玩家得立刻知道
            float vol01 = b.Bag.MaxVolume > 0f ? b.Bag.CurrentVolume / b.Bag.MaxVolume : 0f;
            bool volFull = vol01 > 0.98f || (b.Bag.MaxSlots > 0 && b.Bag.UsedSlots >= b.Bag.MaxSlots);
            UiTheme.Label(new Rect(box.x + 10f, wy + 18f, 240f, 16f),
                "容积 " + b.Bag.CurrentVolume.ToString("0") + "/" + b.Bag.MaxVolume.ToString("0") + " 升　格 "
                + b.Bag.UsedSlots + "/" + b.Bag.MaxSlots,
                11, volFull ? UiTheme.Bad : UiTheme.Dim);

            // 口粮
            UiTheme.Label(new Rect(box.x + 10f, wy + 36f, 240f, 16f),
                "居民 " + b.Base.Residents.Count + " 人　口粮 " + b.Colony.FoodDaysLeft(b.Base, b.Bag).ToString("0.0") + " 天",
                12, UiTheme.Dim);

            // 同伴状态
            string comp;
            if (b.Companion == null)
            {
                comp = "同伴：无";
            }
            else
            {
                var body = b.Companion.Body as CompanionBody;
                comp = "同伴 " + b.Companion.DisplayName + "：" + (body != null ? body.StateName() : "未落地");
            }
            UiTheme.Label(new Rect(box.x + 10f, wy + 54f, 240f, 16f), comp, 12,
                b.Companion != null ? UiTheme.Accent : UiTheme.Dim);

            // 据点范围
            bool inBase = b.IsPlayerInBase();
            UiTheme.Label(new Rect(box.x + 10f, wy + 54f, 240f, 16f),
                inBase ? "● 据点范围内（可建造）" : "○ 据点范围外",
                12, inBase ? UiTheme.Good : UiTheme.Dim);

            // 手上武器
            var weapon = b.CurrentWeapon();
            UiTheme.Label(new Rect(box.x + 10f, wy + 72f, 240f, 16f),
                weapon != null
                    ? "武器 " + weapon.Name + "　伤害 " + weapon.Damage.ToString("0") + "（F / 左键 挥）"
                    : "空手　伤害 1–2（F / 左键 挥）",
                12, weapon != null ? UiTheme.Accent : UiTheme.Text);

            // 手电
            float charge = b.Player.FlashlightCharge;
            bool lightOn = b.Player.FlashlightOn && charge > 0f;
            int batteries = b.Bag.Count("battery");
            bool hasLight = b.Bag.Count("flashlight") > 0;
            string lightText = !hasLight
                ? "手电：没有（搜刮 / 合成）"
                : "手电 " + (lightOn ? "开" : "关") + "　电量 " + charge.ToString("0") + "%　电池 " + batteries + "　T/R";
            UiTheme.Label(new Rect(box.x + 10f, wy + 90f, 240f, 16f), lightText, 12,
                !hasLight ? UiTheme.Dim : (charge < 20f ? UiTheme.Bad : (lightOn ? UiTheme.Accent : UiTheme.Dim)));

            // 现金与欠薪（v10）
            string money = "现金 " + b.Cash + " 元　工资 " + b.DailyWage + "/天";
            Color moneyColor = b.Debt > 0 ? UiTheme.Bad : UiTheme.Accent;
            if (b.Debt > 0) money = "现金 " + b.Cash + " 元　欠薪 " + b.Debt + "（" + b.ArrearsDays + " 天）";
            UiTheme.Label(new Rect(box.x + 10f, wy + 108f, 240f, 16f), money, 12, moneyColor);

            // v36：当前主线目标（新手引导就靠这一行）
            var goal = b.CurrentGoal();
            string goalText = goal == null
                ? (b.Goals != null && b.GoalDoneIndex >= b.Goals.Count ? "主线：全部完成" : "主线：—")
                : "主线 " + (b.GoalDoneIndex + 1) + "/" + (b.Goals != null ? b.Goals.Count : 0) + "：" + goal.Def.Title +
                  (goal.Need > 1 ? "　" + goal.Have + "/" + goal.Need : "") +
                  (goal.Def.RewardCash > 0 ? "　+" + goal.Def.RewardCash + "元" : "");
            UiTheme.Label(new Rect(box.x + 10f, wy + 126f, 240f, 16f), goalText, 12,
                goal != null ? UiTheme.Accent : UiTheme.Good);

            // v39：身上带伤才显示这一条（外伤 / 感染）
            if (b.Injury != null && b.Injury.IsInjured(b.Player)) DrawInjury(b, box);

            // v38：死了就盖一层，只留两个选择
            if (b.DeathPending) DrawDeathOverlay(b);

            // v0.63：开车时右上角常驻一行（跑了几公里、还剩几份油）
            if (b.Driving)
            {
                float dw = 300f;
                Rect drive = new Rect(Screen.width - dw - 12f, 12f, dw, 30f);
                UiTheme.Fill(drive, new Color(0.06f, 0.08f, 0.07f, 0.82f));
                UiTheme.Frame(drive, b.DriveStuck ? UiTheme.Bad : UiTheme.Accent);
                UiTheme.Label(drive, b.DriveHint() + "　V 下车", 12,
                    b.DriveStuck ? UiTheme.Bad : UiTheme.Accent, TextAnchor.MiddleCenter);
            }

            // 互动提示
            if (!string.IsNullOrEmpty(GameInteractor.Hint))
            {
                float hw = 260f;
                Rect hint = new Rect((Screen.width - hw) * 0.5f, Screen.height - 150f, hw, 34f);
                UiTheme.Fill(hint, new Color(0.06f, 0.07f, 0.08f, 0.85f));
                UiTheme.Frame(hint, UiTheme.Accent);
                UiTheme.Label(hint, GameInteractor.Hint, 15, UiTheme.Accent, TextAnchor.MiddleCenter);
            }
        }

        /// v39：外伤 / 感染条。不显示数字解释，直接告诉玩家"会不会死、怎么治"
        static void DrawInjury(GameBootstrap b, Rect box)
        {
            Rect r = new Rect(box.x, box.y + box.height + 6f, box.width, 88f);
            UiTheme.Fill(r, new Color(0.10f, 0.05f, 0.05f, 0.85f));
            UiTheme.Frame(r, UiTheme.Bad);

            float w = b.Player.Wound;
            float inf = b.Player.Infection;
            string line1 = "外伤 " + w.ToString("0");
            if (w >= Game.Sim.Survival.InjurySystem.BleedAboveWound) line1 += "（正在流血）";
            if (w >= Game.Sim.Survival.InjurySystem.InfectAboveWound) line1 += "（不包会感染）";

            UiTheme.Label(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 16f), line1, 12, UiTheme.Bad);

            string line2 = "感染 " + inf.ToString("0");
            if (inf <= 0.5f) line2 = "感染 0（还好）";
            else if (inf >= Game.Sim.Survival.InjurySystem.SevereInfection) line2 += "（重感染，会掉血到死）";
            line2 += "　背包里用绷带 / 药片";

            UiTheme.Label(new Rect(r.x + 10f, r.y + 22f, r.width - 20f, 16f), line2, 11,
                inf >= Game.Sim.Survival.InjurySystem.SevereInfection ? UiTheme.Bad : UiTheme.Dim);

            // v0.59：骨折 / 发烧——一样一眼能看出代价
            string line3 = "";
            if (b.Player.Fracture > 0.5f)
                line3 += "骨折 " + b.Player.Fracture.ToString("0") + "（背不动：负重 -" +
                         ((1f - Game.Sim.Survival.InjuryRules.CarryMul(b.Player.Fracture)) * 100f).ToString("0") + "%）";
            if (b.Player.Fever > 0.5f)
            {
                if (line3.Length > 0) line3 += "　";
                line3 += "发烧 " + b.Player.Fever.ToString("0")
                         + (b.Player.Fever >= Game.Sim.Survival.InjuryRules.FeverDamageAbove ? "（高烧掉血）" : "（掉体力）");
            }
            if (line3.Length > 0)
                UiTheme.Label(new Rect(r.x + 10f, r.y + 40f, r.width - 20f, 20f),
                    line3 + (b.Player.Fracture > 0.5f ? "　夹板：据点页" : "　药片能压"), 11, UiTheme.Accent);

            // v0.64：只有"非去不可"才在这里红字催；小伤写"自己弄"，别误导玩家天天跑诊所
            if (b.Player != null)
            {
                bool urgent = b.ClinicUrgent();
                UiTheme.Label(new Rect(r.x + 10f, r.y + 62f, r.width - 20f, 22f),
                    (urgent ? "！必须去诊所：" : "自己处理：") + b.ClinicAdvice(), 10,
                    urgent ? UiTheme.Bad : UiTheme.Dim);
            }
        }

        static void DrawDeathOverlay(GameBootstrap b)
        {
            UiTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.05f, 0.02f, 0.02f, 0.72f));

            float w = 520f, h = 232f;
            Rect panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiTheme.Fill(panel, new Color(0.10f, 0.06f, 0.06f, 0.97f));
            UiTheme.Frame(panel, UiTheme.Bad);

            UiTheme.Label(new Rect(panel.x + 20f, panel.y + 16f, panel.width - 40f, 30f),
                "你倒下了", 22, UiTheme.Bad, TextAnchor.MiddleCenter);
            UiTheme.Label(new Rect(panel.x + 20f, panel.y + 50f, panel.width - 40f, 20f),
                "死过 " + (b.DeathCount + 1) + " 次　背包和据点都还在，不会清档", 12, UiTheme.Dim, TextAnchor.MiddleCenter);

            float by = panel.y + 84f;
            if (UiTheme.Button(new Rect(panel.x + 24f, by, panel.width - 48f, 44f),
                "在原地醒过来（丢一半背包，附近的怪还在）", new Color(0.26f, 0.16f, 0.16f)))
                b.RespawnAtSpot();

            if (UiTheme.Button(new Rect(panel.x + 24f, by + 54f, panel.width - 48f, 44f),
                "回据点醒过来（丢三分之二，还要躺掉一天）", new Color(0.18f, 0.24f, 0.20f)))
                b.RespawnAtBase();

            UiTheme.Label(new Rect(panel.x + 20f, panel.yMax - 26f, panel.width - 40f, 18f),
                "醒来 60 血、饥饿口渴体温体力回到 50", 11, UiTheme.Dim, TextAnchor.MiddleCenter);
        }

        static void DrawStat(Rect box, int row, string label, float value, Color color)
        {
            float y = box.y + 32f + row * 20f;
            UiTheme.Label(new Rect(box.x + 10f, y, 46f, 16f), label, 12, UiTheme.Dim);
            UiTheme.Bar(new Rect(box.x + 58f, y + 3f, 130f, 10f), value / 100f, color);
            UiTheme.Label(new Rect(box.x + 194f, y, 56f, 16f), value.ToString("0"), 11, UiTheme.Dim, TextAnchor.MiddleRight);
        }
    }
}
