// ============================================================
// 【域】Core/Appearance   【锁】新建区，未锁定（v1.2.8 K5 自家场景图映射）
// 职责：决定自家在场上该显示哪张整楼/场景图。
//       已占楼未自建：用修复前/修复后整楼图；建成自建家：按家类型换 5 张场景图之一。
// 规矩：纯 C#，不引用 View/UI；不改占楼、修楼与自建家规则，只做外观路径映射。
// ============================================================
namespace Game.Core.Appearance
{
    public static class HomeLook
    {
        public const string SpriteDir = "Art/Sprites/";
        public const string DefaultBefore = SpriteDir + "building_base_before";
        public const string DefaultAfter = SpriteDir + "building_base_after";

        /// <summary>5 种自建家的场景图文件名（配置缺 Sprite 时兜底）</summary>
        public static string TypeSprite(string homeTypeId)
        {
            switch (homeTypeId)
            {
                case "apartment": return "home_apartment";
                case "warehouse": return "home_warehouse";
                case "hospital": return "home_hospital";
                case "gas_station": return "home_gas_station";
                case "bunker": return "home_bunker";
                default: return "";
            }
        }

        /// <summary>
        /// 自家场景图完整 Resources 路径。
        /// homeSet：是否已占楼；homeTypeId：自建家类型（没建为空）；configuredSprite：home_types.json 的 Sprite；
        /// repairSpritePath：未自建时的修复前/后整楼图路径（由 BuildingRepairSystem 给）。
        /// </summary>
        public static string SpritePath(bool homeSet, string homeTypeId, string configuredSprite, string repairSpritePath)
        {
            if (!homeSet) return "";
            if (!string.IsNullOrEmpty(homeTypeId))
            {
                string name = !string.IsNullOrEmpty(configuredSprite) ? configuredSprite : TypeSprite(homeTypeId);
                if (!string.IsNullOrEmpty(name))
                    return name.StartsWith(SpriteDir) ? name : SpriteDir + name;
            }
            if (!string.IsNullOrEmpty(repairSpritePath)) return repairSpritePath;
            return DefaultBefore;
        }
    }
}
