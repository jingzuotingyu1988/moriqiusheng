// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.2 建筑外观）
// 职责：十二种据点建筑的"零件表"——墙体 + 屋顶 + 门洞 + 窗洞 + 破损缺口，
//       每种楼再带一个一眼能认的特征零件（烟囱 / 十字 / 井架 …）。
// 规矩：零件表是纯数据（离线可验），Build() 只负责把零件摆进场景；颜色一律走 MatLib。
// 说明：尺寸仍从 buildings.json 来（sx/sy/sz），这里不写死每栋楼的大小。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.Art
{
    public static class BuildingKit
    {
        /// <summary>一个零件：什么形状、摆在哪、多大、什么颜色。</summary>
        public struct Part
        {
            public string Name;
            public PrimitiveType Type;
            public Vector3 Pos;      // 相对建筑根（根在 (x, 0, z)）
            public Vector3 Size;     // localScale
            public Vector3 Rot;      // Euler
            public Color Color;
        }

        static readonly Color Glass = new Color(0.45f, 0.55f, 0.62f, 1f);
        static readonly Color Hole = new Color(0.06f, 0.06f, 0.07f, 1f);
        static readonly Color ScreenGreen = new Color(0.42f, 0.78f, 0.50f, 1f);

        /// <summary>每种建筑一眼能认的"特征零件"名字（12 种互不相同）。</summary>
        public static string FeatureOf(string id)
        {
            switch (id)
            {
                case "bed": return "Pillow";            // 床：枕头
                case "stove": return "Chimney";          // 灶台：烟囱
                case "water_collector": return "Funnel"; // 集水器：漏斗
                case "storage": return "Lid";            // 储物箱：箱盖
                case "wall": return "Post";              // 围墙：立柱
                case "farm": return "Row";               // 农田：田垄
                case "workshop": return "Vent";          // 车间：屋顶天窗
                case "charger": return "Screen";         // 充电站：屏幕
                case "repair_shop": return "Sign";       // 修车铺：招牌
                case "clinic": return "Cross";           // 诊所：红十字
                case "mine": return "Derrick";           // 矿井：井架
                case "smelter": return "Furnace";        // 冶炼炉：炉口
                default: return "Body";
            }
        }

        static void Add(List<Part> L, string name, PrimitiveType type,
                        float x, float y, float z, float sx, float sy, float sz, Color c)
        {
            Part p;
            p.Name = name;
            p.Type = type;
            p.Pos = new Vector3(x, y, z);
            p.Size = new Vector3(sx, sy, sz);
            p.Rot = Vector3.zero;
            p.Color = c;
            L.Add(p);
        }

        static void Add(List<Part> L, string name, float x, float y, float z,
                        float sx, float sy, float sz, Color c)
        {
            Add(L, name, PrimitiveType.Cube, x, y, z, sx, sy, sz, c);
        }

        /// <summary>十二种建筑的零件表（纯函数）。未知 id 退回"一块墙体 + 屋顶"。</summary>
        public static List<Part> Parts(string id, float sx, float sy, float sz, int level)
        {
            if (sx <= 0.01f) sx = 1f;
            if (sy <= 0.01f) sy = 1f;
            if (sz <= 0.01f) sz = 1f;

            var L = new List<Part>();
            Color c = Palette.Tier(Palette.Building(id), level);
            Color dark = Shade(c, 0.62f);
            Color light = Shade(c, 1.22f);

            switch (id)
            {
                case "bed":
                    Add(L, "Body", 0f, 0.20f, 0f, sx * 0.88f, 0.40f, sz * 0.92f, c);
                    Add(L, "Pillow", 0f, 0.46f, -sz * 0.34f, sx * 0.62f, 0.12f, sz * 0.16f, light);
                    Add(L, "Headboard", 0f, 0.50f, -sz * 0.48f, sx * 0.95f, 0.80f, 0.08f, dark);
                    Add(L, "Quilt", 0f, 0.43f, sz * 0.12f, sx * 0.82f, 0.08f, sz * 0.55f, dark);
                    break;

                case "stove":
                    Add(L, "Body", 0f, sy * 0.45f, 0f, sx * 0.92f, sy * 0.90f, sz * 0.92f, c);
                    Add(L, "Mouth", 0f, sy * 0.38f, -sz * 0.47f, sx * 0.45f, sy * 0.30f, 0.06f, Palette.Fire);
                    Add(L, "Chimney", PrimitiveType.Cylinder, sx * 0.28f, sy * 1.25f, sz * 0.28f,
                        sx * 0.20f, sy * 0.25f, sz * 0.20f, dark);
                    Add(L, "Pot", PrimitiveType.Cylinder, 0f, sy * 1.02f, 0f, sx * 0.5f, 0.06f, sz * 0.5f, dark);
                    break;

                case "water_collector":
                    Add(L, "Body", PrimitiveType.Cylinder, 0f, sy * 0.5f, 0f, sx * 0.85f, sy * 0.5f, sz * 0.85f, c);
                    Add(L, "Funnel", PrimitiveType.Cylinder, 0f, sy * 1.02f, 0f, sx * 1.0f, 0.05f, sz * 1.0f, dark);
                    Add(L, "Spout", PrimitiveType.Cylinder, sx * 0.3f, sy * 0.2f, -sz * 0.3f,
                        sx * 0.12f, sy * 0.15f, sz * 0.12f, dark);
                    Add(L, "Band", PrimitiveType.Cylinder, 0f, sy * 0.62f, 0f,
                        sx * 0.90f, 0.03f, sz * 0.90f, light);
                    break;

                case "storage":
                    Add(L, "Body", 0f, 0.42f, 0f, sx * 0.95f, 0.84f, sz * 0.95f, c);
                    Add(L, "Lid", 0f, 0.90f, 0f, sx * 1.05f, 0.14f, sz * 1.05f, dark);
                    Add(L, "Latch", 0f, 0.55f, -sz * 0.49f, 0.14f, 0.16f, 0.05f, light);
                    Add(L, "Damage", sx * 0.36f, 0.72f, sz * 0.47f, sx * 0.20f, 0.16f, 0.06f, Hole);
                    break;

                case "wall":
                    Add(L, "Body", 0f, sy * 0.45f, 0f, sx * 0.92f, sy * 0.88f, sz * 0.8f, c);
                    Add(L, "Post", sx * 0.47f, sy * 0.52f, 0f, 0.22f, sy * 1.05f, sz, dark);
                    Add(L, "Post", -sx * 0.47f, sy * 0.52f, 0f, 0.22f, sy * 1.05f, sz, dark);
                    Add(L, "Cap", 0f, sy * 0.95f, 0f, sx, 0.10f, sz, dark);
                    Add(L, "Damage", sx * 0.18f, sy * 0.55f, -sz * 0.42f, sx * 0.25f, sy * 0.30f, 0.06f, Hole);
                    break;

                case "farm":
                    Add(L, "Body", 0f, 0.08f, 0f, sx * 0.96f, 0.16f, sz * 0.96f, c);
                    Add(L, "Row", 0f, 0.19f, -sz * 0.30f, sx * 0.86f, 0.12f, sz * 0.07f, Palette.Grass);
                    Add(L, "Row", 0f, 0.19f, -sz * 0.10f, sx * 0.86f, 0.12f, sz * 0.07f, Palette.Grass);
                    Add(L, "Row", 0f, 0.19f, sz * 0.10f, sx * 0.86f, 0.12f, sz * 0.07f, Palette.Grass);
                    Add(L, "Row", 0f, 0.19f, sz * 0.30f, sx * 0.86f, 0.12f, sz * 0.07f, Palette.Grass);
                    break;

                case "workshop":
                    Add(L, "Body", 0f, sy * 0.43f, 0f, sx * 0.94f, sy * 0.86f, sz * 0.94f, c);
                    Add(L, "Roof", 0f, sy * 0.91f, 0f, sx, 0.16f, sz, dark);
                    Add(L, "Door", 0f, sy * 0.38f, -sz * 0.48f, sx * 0.30f, sy * 0.72f, 0.08f, dark);
                    Add(L, "Window", sx * 0.32f, sy * 0.66f, -sz * 0.47f, sx * 0.22f, sy * 0.20f, 0.06f, Glass);
                    Add(L, "Window", -sx * 0.32f, sy * 0.66f, -sz * 0.47f, sx * 0.22f, sy * 0.20f, 0.06f, Glass);
                    Add(L, "Vent", sx * 0.22f, sy * 0.98f, 0f, sx * 0.16f, 0.14f, sz * 0.30f, light);
                    Add(L, "Damage", sx * 0.36f, sy * 0.70f, sz * 0.47f, sx * 0.20f, sy * 0.18f, 0.06f, Hole);
                    break;

                case "charger":
                    Add(L, "Body", 0f, sy * 0.46f, 0f, sx * 0.9f, sy * 0.92f, sz * 0.9f, c);
                    Add(L, "Screen", 0f, sy * 0.68f, -sz * 0.47f, sx * 0.55f, sy * 0.22f, 0.05f, ScreenGreen);
                    Add(L, "Antenna", PrimitiveType.Cylinder, sx * 0.3f, sy * 1.16f, sz * 0.2f,
                        0.06f, sy * 0.25f, 0.06f, dark);
                    Add(L, "Damage", -sx * 0.34f, sy * 0.30f, -sz * 0.46f, sx * 0.18f, sy * 0.16f, 0.05f, Hole);
                    break;

                case "repair_shop":
                    Add(L, "Body", 0f, sy * 0.42f, 0f, sx * 0.94f, sy * 0.84f, sz * 0.9f, c);
                    Add(L, "Door", 0f, sy * 0.36f, -sz * 0.47f, sx * 0.55f, sy * 0.62f, 0.06f, dark);
                    Add(L, "Window", sx * 0.3f, sy * 0.62f, -sz * 0.46f, sx * 0.2f, sy * 0.2f, 0.05f, Glass);
                    Add(L, "Sign", 0f, sy * 0.88f, -sz * 0.52f, sx * 0.62f, sy * 0.14f, 0.06f, Palette.Fire);
                    Add(L, "Awning", 0f, sy * 0.78f, -sz * 0.56f, sx, 0.06f, sz * 0.22f, dark);
                    Add(L, "Damage", -sx * 0.36f, sy * 0.68f, sz * 0.46f, sx * 0.18f, sy * 0.18f, 0.06f, Hole);
                    break;

                case "clinic":
                    Add(L, "Body", 0f, sy * 0.44f, 0f, sx * 0.94f, sy * 0.88f, sz * 0.94f, c);
                    Add(L, "Door", 0f, sy * 0.35f, -sz * 0.48f, sx * 0.30f, sy * 0.62f, 0.06f, dark);
                    Add(L, "Window", sx * 0.30f, sy * 0.62f, -sz * 0.47f, sx * 0.20f, sy * 0.18f, 0.05f, Glass);
                    Add(L, "Window", -sx * 0.30f, sy * 0.62f, -sz * 0.47f, sx * 0.20f, sy * 0.18f, 0.05f, Glass);
                    Add(L, "Cross", 0f, sy * 0.82f, -sz * 0.49f, sx * 0.08f, sy * 0.22f, 0.05f, Palette.Blood);
                    Add(L, "Cross", 0f, sy * 0.82f, -sz * 0.49f, sx * 0.26f, sy * 0.07f, 0.05f, Palette.Blood);
                    Add(L, "Damage", -sx * 0.38f, sy * 0.24f, sz * 0.47f, sx * 0.16f, sy * 0.16f, 0.05f, Hole);
                    break;

                case "mine":
                    Add(L, "Body", 0f, sy * 0.40f, 0f, sx * 0.9f, sy * 0.8f, sz * 0.9f, c);
                    Add(L, "Shaft", 0f, sy * 0.28f, -sz * 0.46f, sx * 0.28f, sy * 0.5f, 0.08f, Hole);
                    Add(L, "Derrick", 0f, sy * 0.96f, 0f, sx * 0.66f, 0.12f, 0.12f, dark);
                    Add(L, "Derrick", 0f, sy * 0.96f, 0f, 0.12f, 0.12f, sz * 0.66f, dark);
                    Add(L, "Derrick", sx * 0.28f, sy * 0.78f, sz * 0.28f, 0.12f, sy * 0.32f, 0.12f, dark);
                    Add(L, "Derrick", -sx * 0.28f, sy * 0.78f, -sz * 0.28f, 0.12f, sy * 0.32f, 0.12f, dark);
                    Add(L, "Damage", sx * 0.36f, sy * 0.60f, -sz * 0.46f, sx * 0.18f, sy * 0.16f, 0.06f, Hole);
                    break;

                case "smelter":
                    Add(L, "Body", 0f, sy * 0.42f, 0f, sx * 0.9f, sy * 0.84f, sz * 0.9f, c);
                    Add(L, "Furnace", 0f, sy * 0.30f, -sz * 0.46f, sx * 0.40f, sy * 0.24f, 0.06f, Palette.Fire);
                    Add(L, "Chimney", PrimitiveType.Cylinder, sx * 0.28f, sy * 1.20f, sz * 0.22f,
                        sx * 0.20f, sy * 0.35f, sz * 0.20f, dark);
                    Add(L, "Slag", sx * 0.55f, 0.12f, sz * 0.45f, sx * 0.25f, 0.22f, sz * 0.25f, dark);
                    Add(L, "Damage", -sx * 0.32f, sy * 0.68f, sz * 0.46f, sx * 0.18f, sy * 0.16f, 0.06f, Hole);
                    break;

                default:
                    Add(L, "Body", 0f, sy * 0.44f, 0f, sx * 0.94f, sy * 0.88f, sz * 0.94f, c);
                    Add(L, "Roof", 0f, sy * 0.92f, 0f, sx, 0.14f, sz, dark);
                    Add(L, "Door", 0f, sy * 0.3f, -sz * 0.48f, sx * 0.3f, sy * 0.55f, 0.06f, dark);
                    break;
            }

            return L;
        }

        /// <summary>把零件表真的摆进场景，返回建筑根。整体挂一个 BoxCollider（跟旧版一样挡住人）。</summary>
        public static GameObject Build(Transform parent, string id, float x, float z, float sx, float sy, float sz, int level)
        {
            var parts = Parts(id, sx, sy, sz, level);

            var root = new GameObject("Building_" + id);
            root.transform.position = new Vector3(x, 0f, z);

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(sx, sy, sz);
            box.center = new Vector3(0f, sy * 0.5f, 0f);

            for (int i = 0; i < parts.Count; i++)
            {
                Part p = parts[i];
                var go = GameObject.CreatePrimitive(p.Type);
                go.name = p.Name;
                var t = go.transform;
                t.SetParent(root.transform, false);
                t.localPosition = p.Pos;
                t.localScale = p.Size;
                if (p.Rot.x != 0f || p.Rot.y != 0f || p.Rot.z != 0f)
                    t.localRotation = Quaternion.Euler(p.Rot);

                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);   // 零件不参与物理，挡人靠根上那一块碰撞体

                var r = go.GetComponent<Renderer>();
                MatLib.Paint(r, p.Color);
            }

            // v1.1.4：灶口、炉口挂一盏暖色点光，夜里能照出个方向
            if (id == "stove" || id == "smelter")
                Atmosphere.AddWarmLight(root, new Vector3(0f, sy * 0.5f, -sz * 0.75f),
                    Atmosphere.FireLightRange, Atmosphere.FireLightIntensity);

            // v1.1.6：远处自动不画（按画质档位的可见距离）
            root.AddComponent<DistanceCull>();

            if (parent != null) root.transform.SetParent(parent, true);
            return root;
        }

        static Color Shade(Color c, float k)
        {
            return new Color(C01(c.r * k), C01(c.g * k), C01(c.b * k), 1f);
        }

        static float C01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}