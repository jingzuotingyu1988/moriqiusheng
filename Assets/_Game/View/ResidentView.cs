// ============================================================
// 【域】View   【锁】新建区，未锁定（v0.82 人物表现）
// 职责：一个居民的身体——在自己的点附近走来走去，站着的时候会微微晃。
// 规矩：只管走路和姿态，不改任何数据；换岗由 ColonyVisual 统一调 SetJob。
// 说明：据点里不判碰撞。地方就那么点大，撞上也无所谓，别为这个上寻路。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;

namespace Game.View
{
    public class ResidentView : MonoBehaviour
    {
        public string ResidentName;
        public ActKind Kind;

        Game.View.Art.HumanRig _rig;
        Transform _pivot;

        Vector3 _home;
        Vector3 _target;
        float _wait;
        float _speed = 1f;
        float _roam = 3f;
        bool _hasTarget;

        public void Init(string name, string job, Vector3 home, Vector3 spawn)
        {
            ResidentName = name;
            transform.position = spawn;
            _home = home;
            _pivot = transform;

            // v1.1.3：六段人形 + 按岗位穿着（OutfitKit 配衣服）
            _rig = new Game.View.Art.HumanRig();
            _rig.Build(transform, Game.View.Art.OutfitKit.ForJob(job), 0.92f);

            ApplyJob(job);
            _wait = Random.Range(0f, 2f);   // 别一群人同时起步
        }

        /// <summary>换岗：换颜色、换速度、换晃悠半径。位置慢慢走过去，不瞬移。</summary>
        public void SetJob(string job)
        {
            ApplyJob(job);
            _hasTarget = false;
        }

        public void SetHome(Vector3 home)
        {
            _home = home;
            _hasTarget = false;
        }

        void ApplyJob(string job)
        {
            Kind = ResidentBrain.KindOf(job);
            _speed = ResidentBrain.WalkSpeedOf(Kind);
            _roam = ResidentBrain.RoamRadiusOf(Kind);
            _rig.Recolor(Game.View.Art.OutfitKit.ForKind(Kind));   // v1.1.3：按岗位换衣服
        }

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null) return;
            if (b.Clock != null && b.Clock.Paused) { _rig.Animate(Time.deltaTime, 0f, -1f); return; }

            if (!_hasTarget)
            {
                _wait -= Time.deltaTime;
                _rig.Animate(Time.deltaTime, 0f, -1f);
                if (_wait > 0f) return;

                _target = NewTarget();
                _hasTarget = true;
                _wait = Random.Range(2.5f, 6f);
            }

            Vector3 me = transform.position;
            Vector3 to = _target - me;
            to.y = 0f;
            float dist = to.magnitude;

            if (dist < 0.25f)
            {
                _hasTarget = false;
                _rig.Animate(Time.deltaTime, 0f, -1f);
                return;
            }

            Vector3 dir = to / dist;
            float step = _speed * Time.deltaTime;
            if (step > dist) step = dist;
            transform.position = me + dir * step;

            // 慢慢转过去，别像贴图一样瞬间甩头
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);

            _rig.Animate(Time.deltaTime, 1f, -1f);
        }

        Vector3 NewTarget()
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = Random.Range(0.4f, _roam);
            Vector3 p = _home + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            p.y = 0f;

            GameBootstrap b = GameBootstrap.I;
            if (b != null && !b.IsPointInBase(p.x, p.z)) return _home;   // 别走出围墙
            return p;
        }
    }
}
