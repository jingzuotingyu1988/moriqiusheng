// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.3 角色外观）
// 职责：给一个人配一套衣服颜色（上衣 / 裤子 / 皮肤）。按岗位查表，纯函数。
// 规矩：不碰场景、不碰材质；颜色只从 Palette 和 ResidentBrain.SkinOf 取，不另写新色号。
// 说明：换职业的衣服只改这张表；玩家、同伴、敌人也走这里，保证全场景同一套。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public struct Outfit
    {
        public Color Shirt;   // 上衣
        public Color Pants;   // 裤子
        public Color Skin;    // 皮肤
    }

    public static class OutfitKit
    {
        /// <summary>按岗位类型配衣服：上衣 = 岗位色，裤子 = 同色压暗，皮肤 = 调色板皮肤色。</summary>
        public static Outfit ForKind(ActKind kind)
        {
            Color shirt = ResidentBrain.SkinOf(kind);
            return new Outfit { Shirt = shirt, Pants = Shade(shirt, 0.72f), Skin = Palette.BodySkin };
        }

        /// <summary>按 jobs.json 的岗位 id 配衣服（不认识的岗位按待业处理）。</summary>
        public static Outfit ForJob(string job)
        {
            return ForKind(ResidentBrain.KindOf(job));
        }

        /// <summary>玩家：蓝上衣（跟同伴的黄一眼分得开）。</summary>
        public static Outfit Player()
        {
            return new Outfit { Shirt = Palette.Player, Pants = Shade(Palette.Player, 0.72f), Skin = Palette.BodySkin };
        }

        /// <summary>同伴：黄上衣。</summary>
        public static Outfit Companion()
        {
            return new Outfit { Shirt = Palette.Companion, Pants = Shade(Palette.Companion, 0.72f), Skin = Palette.BodySkin };
        }

        /// <summary>怪：通体一个色（保持原来的识别方式），裤子压暗、头提亮。</summary>
        public static Outfit ForCreature(Color skin)
        {
            return new Outfit { Shirt = skin, Pants = Shade(skin, 0.78f), Skin = Shade(skin, 1.18f) };
        }

        /// <summary>亮度缩放（三通道同比例，夹在 0~1）。</summary>
        public static Color Shade(Color c, float k)
        {
            return new Color(Clamp01(c.r * k), Clamp01(c.g * k), Clamp01(c.b * k), c.a);
        }

        static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}