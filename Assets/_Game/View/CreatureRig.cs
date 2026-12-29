// ============================================================
// 【域】View   【锁】新建区，未锁定（v0.82 人物表现；v1.1.3 接 HumanRig 六段人形）
// 职责：怪物的身体——直接包一层 HumanRig（六段人形 + 摆动），对外保留旧的字段和静态曲线。
// 规矩：只做身体和动作，不管去哪、不管打谁；位置由外面控制。
// ============================================================
using UnityEngine;

namespace Game.View
{
    public class CreatureRig
    {
        readonly Game.View.Art.HumanRig _rig = new Game.View.Art.HumanRig();

        public Transform Pivot { get { return _rig.Pivot; } }
        public Transform Body { get { return _rig.Torso; } }
        public Transform Head { get { return _rig.Head; } }
        public Transform HipL { get { return _rig.HipL; } }
        public Transform HipR { get { return _rig.HipR; } }
        public Transform ShoulderL { get { return _rig.ShoulderL; } }
        public Transform ShoulderR { get { return _rig.ShoulderR; } }

        // ---------------- 纯数值曲线（转发 HumanRig，老调用点不用改） ----------------

        public static float LegSwing(float phase) { return Game.View.Art.HumanRig.LegSwing(phase); }
        public static float BobHeight(float phase) { return Game.View.Art.HumanRig.BobHeight(phase); }
        public static float Lunge(float t01) { return Game.View.Art.HumanRig.Lunge(t01); }
        public static float FallAngle(float t01) { return Game.View.Art.HumanRig.FallAngle(t01); }

        // ---------------- 造身体 ----------------

        public void Build(Transform parent, Color skin, float scale)
        {
            _rig.Build(parent, Game.View.Art.OutfitKit.ForCreature(skin), scale);
        }

        // ---------------- 每帧动 ----------------

        public void Animate(float dt, float move01, float attack01)
        {
            _rig.Animate(dt, move01, attack01);
        }

        public void SetFall(float t01)
        {
            _rig.SetFall(t01);
        }

        public static Color Lighter(Color c, float k)
        {
            return Game.View.Art.OutfitKit.Shade(c, k);
        }

        public static Color Darker(Color c, float k)
        {
            return Game.View.Art.OutfitKit.Shade(c, k);
        }
    }
}