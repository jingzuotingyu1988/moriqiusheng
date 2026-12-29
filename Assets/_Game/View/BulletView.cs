
// ============================================================
// 【域】View   【锁】新建区，未锁定（v1.0.2 子弹表现）
// 职责：一颗子弹的小方块——从枪口飞到目标，到了回调一次，然后自己消失。
// 规矩：不打伤害（伤害由 PlayerShoot 在 OnArrive 里做）；不做碰撞体。
// 说明：为什么不做即时命中的射线——子弹飞过去有飞行时间，玩家看得见"我打出去了"，
//       而且目标在前面跑的时候子弹会追到它当时的位置，手感比瞬间掉血好。
//       2 秒没到也强制落地，防止目标坐标异常导致子弹永远飞。
// ============================================================
using UnityEngine;

namespace Game.View
{
    public class BulletView : MonoBehaviour
    {
        /// <summary>飞到目标点时回调一次（打伤害用）。</summary>
        public System.Action OnArrive;

        Vector3 _to;
        float _speed = 55f;
        float _life;

        /// <summary>造一颗子弹。速度 0 或负数按 55 米/秒。</summary>
        public static BulletView Spawn(Vector3 from, Vector3 to, float speed)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Bullet";

            Transform t = go.transform;
            if (t != null)
            {
                t.position = from;
                t.localScale = new Vector3(0.12f, 0.12f, 0.12f);
            }

            // 子弹不参与任何物理：省性能，也避免撞到玩家自己
            var col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // 亮黄，夜里也看得见
            var r = go.GetComponent<Renderer>();
            if (r != null) Game.View.Art.MatLib.Paint(r, Game.View.Art.Palette.Bullet);

            var bv = go.AddComponent<BulletView>();
            if (bv != null)
            {
                bv._to = to;
                bv._speed = speed <= 0f ? 55f : speed;
            }
            return bv;
        }

        void Update()
        {
            _life += Time.deltaTime;
            if (_life > 2f) { Arrive(); return; }

            Vector3 p = transform.position;
            p = Vector3.MoveTowards(p, _to, _speed * Time.deltaTime);
            transform.position = p;

            if ((p - _to).sqrMagnitude < 0.04f) Arrive();   // 20 厘米内算到了
        }

        void Arrive()
        {
            var cb = OnArrive;
            OnArrive = null;          // 只回调一次，别重复打伤害
            if (cb != null) cb();
            Destroy(gameObject);
        }
    }
}
