// ============================================================
// 【域】Core/Ai   【锁】L1 未锁定
// 职责：拼提示词。要求模型只输出 JSON，且材料只能从我给的清单里挑。
// 规矩：提示词里不许出现具体物品 id（那是配置的事），清单由外面传进来。
// ============================================================
namespace Game.Core.Ai
{
    public static class AiPrompt
    {
        public static string System()
        {
            return "你是末日生存游戏的数据生成器。你只输出一个 JSON 对象，不写解释，不用 Markdown 代码块。"
                 + "JSON 结构：{\"name\":中文物品名(不超过12字),\"category\":tool 或 consume 或 material,\"weight\":数值(0.1到8,单位公斤),"
                 + "\"cost\":[{\"id\":材料id,\"count\":整数}]}。"
                 + "cost 里 1 到 3 项，每项 count 是 1 到 10 的整数，id 必须来自用户给你的材料清单，不许自己编。";
        }

        public static string User(string idea, string materialList)
        {
            return "玩家想要：" + idea
                 + "\n\n可用材料（格式 id=名字）：\n" + materialList
                 + "\n\n要求：物品越强力，用的材料越多越贵；不要出现清单以外的 id。"
                 + "只输出 JSON，例如：{\"name\":\"拆门撬棍\",\"category\":\"tool\",\"weight\":1.8,"
                 + "\"cost\":[{\"id\":\"scrap\",\"count\":3},{\"id\":\"wood\",\"count\":1}]}";
        }
    }
}
