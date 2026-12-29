// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.3 角色外观）
// 职责：六段人形（头 / 身 / 两臂 / 两腿）+ 简易骨骼摆动。
// 规矩：只做身体和动作，不管去哪、不管打谁；颜色由传进来的 Outfit 决定，不写死。
// 说明：正式美术进来后把 Part() 里那几个 Primitive 换成 SkinnedMesh 就行，
//       Animate() 和下面那组静态曲线可以原样留着（只输出数值）。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public class HumanRig
    {
        // 六段：头、身、左臂、右臂、左腿、右腿
        public const int SegmentCount = 6;
        public static readonly string[] SegmentNames = { "Head", "Torso", "ArmL", "ArmR", "LegL", "LegR" };

        public Transform Pivot;      // 上下颠 + 倒地都作用在这一层
        public Transform Head;
        public Transform Torso;
        public Transform ArmL, ArmR;
        public Transform LegL, LegR;

        // 关节：转动点，不在关节上挂网格
        public Transform HipL, HipR;
        public Transform ShoulderL, ShoulderR;

        float _phase;
        float _lunge;
        float _fall;

        // ---------------- 纯数值曲线（离线可验） ----------------

        /// <summary>腿摆角度（度）。左右腿取相反相位。</summary>
        public static float LegSwing(float phase)
        {
            return Mathf.Sin(phase) * 32f;
        }

        /// <summary>手臂摆角（度）：跟着腿反向摆，幅度 0.7 倍。</summary>
        public static float ArmSwing(float legDeg)
        {
            return -legDeg * 0.7f;
        }

        /// <summary>走路时上下颠多少（米，0~0.06）。</summary>
        public static float BobHeight(float phase)
        {
            float v = Mathf.Abs(Mathf.Sin(phase));
            return v * 0.06f;
        }

        /// <summary>走路时身子前倾角度（度）：站着 0，全速 4。</summary>
        public static float LeanAngle(float move01)
        {
            float m = move01 < 0f ? 0f : (move01 > 1f ? 1f : move01);
            return 4f * m;
        }

        /// <summary>咬人前扑位移（米）：0 → 0.45 → 0，三角波。</summary>
        public static float Lunge(float t01)
        {
            float t = t01 < 0f ? 0f : (t01 > 1f ? 1f : t01);
            return (t < 0.5f ? t * 2f : (1f - t) * 2f) * 0.45f;
        }

        /// <summary>倒地角度（度）：0 → 90。</summary>
        public static float FallAngle(float t01)
        {
            float t = t01 < 0f ? 0f : (t01 > 1f ? 1f : t01);
            return 90f * t;
        }

        // ---------------- 造身体 ----------------

        public void Build(Transform parent, Outfit o, float scale)
        {
            if (scale <= 0.01f) scale = 1f;

            Pivot = NewNode("Pivot", parent);
            Pivot.localPosition = Vector3.zero;

            Torso = Part(Pivot, "Torso", PrimitiveType.Cube, o.Shirt,
                         new Vector3(0f, 0.95f, 0f), new Vector3(0.56f, 0.78f, 0.34f));

            Head = Part(Pivot, "Head", PrimitiveType.Sphere, o.Skin,
                        new Vector3(0f, 1.52f, 0f), new Vector3(0.36f, 0.38f, 0.36f));

            // 髋关节：腿从髋往下挂，转髋就等于摆腿
            HipL = Joint(Pivot, "HipL", new Vector3(-0.15f, 0.62f, 0f));
            LegL = Part(HipL, "LegL", PrimitiveType.Cube, o.Pants,
                        new Vector3(0f, -0.31f, 0f), new Vector3(0.19f, 0.62f, 0.19f));

            HipR = Joint(Pivot, "HipR", new Vector3(0.15f, 0.62f, 0f));
            LegR = Part(HipR, "LegR", PrimitiveType.Cube, o.Pants,
                        new Vector3(0f, -0.31f, 0f), new Vector3(0.19f, 0.62f, 0.19f));

            // 肩关节：胳膊从肩往下挂
            ShoulderL = Joint(Pivot, "ShoulderL", new Vector3(-0.37f, 1.24f, 0f));
            ArmL = Part(ShoulderL, "ArmL", PrimitiveType.Cube, o.Shirt,
                        new Vector3(0f, -0.26f, 0f), new Vector3(0.15f, 0.52f, 0.15f));

            ShoulderR = Joint(Pivot, "ShoulderR", new Vector3(0.37f, 1.24f, 0f));
            ArmR = Part(ShoulderR, "ArmR", PrimitiveType.Cube, o.Shirt,
                        new Vector3(0f, -0.26f, 0f), new Vector3(0.15f, 0.52f, 0.15f));

            Pivot.localScale = new Vector3(scale, scale, scale);
        }

        // ---------------- 每帧动 ----------------

        /// <summary>
        /// move01：这帧走得多快（0 站着，1 全速）；attack01：咬/挥的进度（-1 = 没在动）。
        /// </summary>
        public void Animate(float dt, float move01, float attack01)
        {
            if (Pivot == null) return;

            if (move01 < 0f) move01 = 0f;
            if (move01 > 1f) move01 = 1f;

            _phase += dt * (3f + 9f * move01);
            if (_phase > 1000f) _phase -= 1000f;   // 别让浮点越长越糙

            float swing = LegSwing(_phase) * move01;

            SetLocalRotX(HipL, swing);
            SetLocalRotX(HipR, -swing);
            SetLocalRotX(ShoulderL, ArmSwing(swing));
            SetLocalRotX(ShoulderR, -ArmSwing(swing));

            if (Torso != null) Torso.localRotation = Quaternion.Euler(LeanAngle(move01), 0f, 0f);

            // 咬人前扑：短促地往前一顶，然后再收回来
            if (attack01 >= 0f)
            {
                _lunge = Lunge(attack01);
                SetLocalRotX(ShoulderL, -70f);
                SetLocalRotX(ShoulderR, -70f);
            }
            else
            {
                _lunge = 0f;
            }

            Vector3 p = new Vector3(0f, BobHeight(_phase) * move01, _lunge);
            if (_fall > 0f) p.y -= 0.55f * _fall;      // 倒下去人会贴地
            Pivot.localPosition = p;

            if (_fall > 0f)
                Pivot.localRotation = Quaternion.Euler(0f, 0f, -FallAngle(_fall));
        }

        /// <summary>倒地进度 0~1（死了以后由外面往上推）。</summary>
        public void SetFall(float t01)
        {
            _fall = t01 < 0f ? 0f : (t01 > 1f ? 1f : t01);
        }

        /// <summary>换衣服：只换六段各自的共享材质，不重建身体。</summary>
        public void Recolor(Outfit o)
        {
            PaintPart(Torso, o.Shirt);
            PaintPart(ArmL, o.Shirt);
            PaintPart(ArmR, o.Shirt);
            PaintPart(LegL, o.Pants);
            PaintPart(LegR, o.Pants);
            PaintPart(Head, o.Skin);
        }

        static void PaintPart(Transform t, Color c)
        {
            if (t == null) return;
            var r = t.GetComponent<Renderer>();
            MatLib.Paint(r, c);
        }

        // ---------------- 小工具 ----------------

        static Transform NewNode(string name, Transform parent)
        {
            var go = new GameObject(name);
            var t = go.transform;
            if (parent != null) t.SetParent(parent, false);
            return t;
        }

        static Transform Joint(Transform parent, string name, Vector3 local)
        {
            var t = NewNode(name, parent);
            t.localPosition = local;
            return t;
        }

        static Transform Part(Transform parent, string name, PrimitiveType type, Color color,
                              Vector3 local, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var t = go.transform;
            if (parent != null) t.SetParent(parent, false);
            t.localPosition = local;
            t.localScale = scale;

            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);      // 身体不参与物理

            var r = go.GetComponent<Renderer>();
            MatLib.Paint(r, color);

            return t;
        }

        static void SetLocalRotX(Transform t, float degrees)
        {
            if (t == null) return;
            t.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }
    }
}