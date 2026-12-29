// ============================================================
// 【域】Sim/Survival   【锁】L1 未锁定
// 职责：诊所收费——四种伤各花多少钱、能治好多少。
//       参考真实公立医院价：挂号 10–50 元、门诊抗生素 50–200、
//       骨折复位打石膏 300–2000、住院一天 100–300。
//       末世物价按"钱更难挣"往上抬一档，但保持"贵的能救命、便宜的只能缓"。
// 规矩：纯 C#；费用和疗效都在这里，界面与断言都调这里，不在 UI 里算。
// ============================================================
namespace Game.Sim.Survival
{
    public static class ClinicRules
    {
        // 挂号费（每次进门都收），后续处置另算
        public const int RegisterFee = 50;

        // 四项处置的基价
        public const int DressingFee = 60;      // 清创包扎（外伤 / 感染）
        public const int AntibioticFee = 260;   // 抗生素（感染 / 发烧）
        public const int BoneSetFee = 500;      // 正骨 + 石膏（骨折）
        public const int WardFeePerDay = 180;   // 住院一天（四种伤一起养）

        // 疗效
        public const float DressingHeal = 60f;      // 清创：外伤 -60、感染 -20
        public const float DressingInfectionHeal = 20f;
        public const float AntibioticHeal = 55f;    // 抗生素：感染 -55、发烧 -40
        public const float AntibioticFeverHeal = 40f;
        public const float BoneSetHeal = 55f;       // 正骨：骨折 -55（比夹板的 40 强）
        public const float WardHealPerDay = 25f;    // 住院一天：四样各减 25，体力回满

        public const string KindDressing = "dressing";
        public const string KindAntibiotic = "antibiotic";
        public const string KindBoneSet = "boneset";
        public const string KindWard = "ward";

        public static string NameOf(string kind)
        {
            switch (kind)
            {
                case KindDressing: return "清创包扎";
                case KindAntibiotic: return "抗生素";
                case KindBoneSet: return "正骨打石膏";
                case KindWard: return "住院一天";
                default: return kind;
            }
        }

        /// 这次去诊所一共要多少（含挂号）
        public static int FeeOf(string kind)
        {
            switch (kind)
            {
                case KindDressing: return RegisterFee + DressingFee;
                case KindAntibiotic: return RegisterFee + AntibioticFee;
                case KindBoneSet: return RegisterFee + BoneSetFee;
                case KindWard: return RegisterFee + WardFeePerDay;
                default: return RegisterFee;
            }
        }

        /// 这项处置现在有没有必要（没这个伤就别花冤枉钱）
        public static bool Needed(string kind, float wound, float infection, float fracture, float fever)
        {
            switch (kind)
            {
                case KindDressing: return wound > 0.5f || infection > 0.5f;
                case KindAntibiotic: return infection > 0.5f || fever > 0.5f;
                case KindBoneSet: return fracture > 0.5f;
                case KindWard:
                    return wound > 0.5f || infection > 0.5f || fracture > 0.5f || fever > 0.5f;
                default: return false;
            }
        }

        /// 一句话说清这项能治到什么程度（界面用）
        public static string EffectOf(string kind)
        {
            switch (kind)
            {
                case KindDressing: return "外伤 -" + DressingHeal.ToString("0") + "、感染 -" + DressingInfectionHeal.ToString("0");
                case KindAntibiotic: return "感染 -" + AntibioticHeal.ToString("0") + "、发烧 -" + AntibioticFeverHeal.ToString("0");
                case KindBoneSet: return "骨折 -" + BoneSetHeal.ToString("0") + "（比夹板强）";
                case KindWard: return "四种伤各 -" + WardHealPerDay.ToString("0") + "，体力回满";
                default: return "";
            }
        }
    }

    /// v0.64：分诊——哪些伤**非去诊所不可**，哪些在家自己弄就行。
    /// 目的：别让小擦伤把玩家拴在"家—诊所"这条路上。
    /// 口径（现实）：能自己处理的是清创、包扎、吃片药；需要医生的只有——
    ///   深伤口要缝合、感染要处方抗生素、高烧要打针、断骨要复位打石膏。
    public enum TriageKind
    {
        Fine = 0,        // 没伤
        SelfCare = 1,    // 家里弄，别往诊所跑
        BetterGo = 2,    // 能拖，但去了好得快
        MustGo = 3       // 非去不可（自己弄不好，会恶化）
    }

    public static class ClinicTriage
    {
        /// 外伤 25 以内：自己冲洗包扎就行
        public const float WoundSelfMax = 25f;
        /// 外伤 70 以上：伤口太深，自己包不住，必须缝合
        public const float WoundMust = 70f;
        /// 感染 40 起：药片压不住，要处方抗生素
        public const float InfectionMust = 40f;
        /// 体温 40 起：算高烧；60 以上必须去打针
        public const float FeverSelfMax = 40f;
        public const float FeverMust = 60f;
        /// 断骨又带感染：两条叠一起，必须去
        public const float FractureInfectionMust = 25f;

        public static TriageKind Judge(float wound, float infection, float fracture, float fever)
        {
            bool any = wound > 0.5f || infection > 0.5f || fracture > 0.5f || fever > 0.5f;
            if (!any) return TriageKind.Fine;

            // 非去不可的四条
            if (infection >= InfectionMust) return TriageKind.MustGo;
            if (fever >= FeverMust) return TriageKind.MustGo;
            if (wound >= WoundMust) return TriageKind.MustGo;
            if (fracture > 0.5f && infection >= FractureInfectionMust) return TriageKind.MustGo;

            // 能拖但去了更好
            if (wound > WoundSelfMax) return TriageKind.BetterGo;      // 25–70
            if (fever > FeverSelfMax) return TriageKind.BetterGo;      // 40–60
            if (fracture > 0.5f) return TriageKind.BetterGo;           // 断骨：夹板能撑，正骨快

            return TriageKind.SelfCare;
        }

        /// 一句人话（据点页诊所面板顶上显示这句）
        public static string Advice(float wound, float infection, float fracture, float fever)
        {
            switch (Judge(wound, infection, fracture, fever))
            {
                case TriageKind.Fine:
                    return "没伤，别来花钱";
                case TriageKind.SelfCare:
                    return "这点伤自己弄就行：冲洗、绷带、药片——不用跑诊所";
                case TriageKind.BetterGo:
                    if (fracture > 0.5f) return "断骨夹板能撑（一天自愈 4 点，走不快），正骨一次好 55 点——去不去看你急不急";
                    if (fever > FeverSelfMax) return "有点高烧，药片能压；压不下去再来";
                    return "伤口不小，自己包得慢、还容易感染；去清创一次好 60 点";
                case TriageKind.MustGo:
                    if (infection >= InfectionMust) return "感染 " + infection.ToString("0") + "：药片压不住了，必须去用抗生素（不打会烂到掉血）";
                    if (fever >= FeverMust) return "高烧 " + fever.ToString("0") + "：自己退不下来，必须去打针";
                    if (wound >= WoundMust) return "伤口太深（" + wound.ToString("0") + "），自己包不住，必须缝合";
                    return "断骨带感染，两条叠一起——必须去诊所";
            }
            return "";
        }

        /// 只有这个才在 HUD 上红字催（MustGo）
        public static bool Urgent(float wound, float infection, float fracture, float fever)
        {
            return Judge(wound, infection, fracture, fever) == TriageKind.MustGo;
        }
    }
}
