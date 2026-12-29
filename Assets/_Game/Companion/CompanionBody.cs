// ============================================================
// 【域】Companion/Body   【锁】L1 未锁定
// 职责：同伴的"身体"。收到意图后走过去：跟着你 / 回据点干活 / 站着。
// 规矩：这里只管走路，不做决策（决策在 Brain）、不生成台词（在 Mouth）。
// 说明：v1.0.9 起改成"先问 CompanionPath 要一步方向，问不到才直冲"。
//       绕不开就直冲是兜底，不是主路——保证哪怕格网坏了也不会站着不动。
//       另外加了"卡住超时叫回来"：同伴被围在墙外/卡进缝里，3 秒挪不动就直接挪到玩家身后。
// ============================================================
using UnityEngine;

namespace Game.Companion
{
    [RequireComponent(typeof(CharacterController))]
    public class CompanionBody : MonoBehaviour, IBody
    {
        [Header("跟谁")]
        public Transform FollowTarget;

        [Header("去哪干活")]
        public Transform WorkPoint;

        [Header("跟随保持距离（米）")]
        public float FollowDistance = 2.6f;

        [Header("干活位置容差（米）")]
        public float WorkDistance = 0.9f;

        [Header("走路 / 追赶速度")]
        public float WalkSpeed = 3.2f;
        public float ChaseSpeed = 5.6f;

        [Header("重力 / 转身")]
        public float Gravity = -22f;
        public float TurnSpeed = 10f;

        public CompanionIntent Current { get; private set; }

        [Header("v1.0.9：卡住多少秒就挪回玩家身边")]
        public float StuckSeconds = 3f;

        CharacterController _cc;
        float _vy;

        CompanionPath _path;
        float _stuckTimer;
        Vector3 _lastPos;
        bool _warping;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _path = GetComponent<CompanionPath>();
            if (_path == null) _path = gameObject.AddComponent<CompanionPath>();   // v1.0.9：没有就挂一个
            _lastPos = transform.position;
        }

        public void Execute(CompanionIntent intent)
        {
            Current = intent;
        }

        void Update()
        {
            if (_cc == null) return;

            Game.Core.Bootstrap.GameBootstrap game = Game.Core.Bootstrap.GameBootstrap.I;
            if (game != null && game.Clock != null && game.Clock.Paused) return;

            Transform target = null;
            float stopAt = 0f;
            float speed = WalkSpeed;

            switch (Current)
            {
                case CompanionIntent.Follow:
                    target = FollowTarget; stopAt = FollowDistance; speed = ChaseSpeed;
                    break;
                case CompanionIntent.Talk:
                    target = FollowTarget; stopAt = FollowDistance; speed = WalkSpeed;
                    break;
                case CompanionIntent.Work:
                    target = WorkPoint; stopAt = WorkDistance; speed = WalkSpeed;
                    break;
            }

            Vector3 dir = Vector3.zero;
            if (target != null)
            {
                Vector3 to = target.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;

                // 多留 0.2 米余量，避免站着来回抖
                if (dist > stopAt + 0.2f && dist > 0.001f)
                {
                    Vector3 step;
                    if (!_warping && _path != null && _path.TryStep(transform.position, target.position, out step))
                        dir = step;                     // v1.0.9：跟着算出来的路走
                    else
                        dir = to.normalized;            // 没路 / 算不出来 → 直冲兜底
                }
            }

            if (_cc.isGrounded && _vy < 0f) _vy = -2f;
            _vy += Gravity * Time.deltaTime;

            Vector3 motion = dir * speed + Vector3.up * _vy;
            _cc.Move(motion * Time.deltaTime);

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion want = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, TurnSpeed * Time.deltaTime);
            }

            CheckStuck(dir, target, stopAt);   // v1.0.9：卡住就往回叫
        }

        /// <summary>
        /// 想走却挪不动、而且算不出路，累计到 StuckSeconds 就挪到玩家身后。
        /// 只在"确实有目标、确实在使劲走"的时候才算，站着不动不算卡住。
        /// </summary>
        void CheckStuck(Vector3 dir, Transform target, float stopAt)
        {
            float moved = (transform.position - _lastPos).magnitude;
            _lastPos = transform.position;

            if (_warping || target == null || dir.sqrMagnitude < 0.001f) { _stuckTimer = 0f; return; }

            Vector3 to = target.position - transform.position;
            to.y = 0f;
            bool farEnough = to.magnitude > stopAt + 3f;   // 离得近就别乱传
            bool noPath = _path != null && _path.NoPath;

            if (farEnough && noPath && moved < 0.02f) _stuckTimer += Time.deltaTime;
            else _stuckTimer = 0f;

            if (_stuckTimer < StuckSeconds || FollowTarget == null) return;

            _stuckTimer = 0f;
            Vector3 behind = FollowTarget.position - FollowTarget.forward * Mathf.Max(1.2f, FollowDistance);
            WarpTo(behind);
            var agent = GetComponent<CompanionAgent>();
            if (agent != null)
            {
                if (agent.Combat != null) agent.Combat.ResetHp(agent.Combat.MaxHp);   // 卡住的同伴顺手把血补满，别让它卡着死
                agent.Say("stuck");
            }
        }

        /// <summary>绕过 CharacterController 强行挪一段（直接改 position 会被它拽回来）</summary>
        void WarpTo(Vector3 pos)
        {
            if (_cc == null) return;
            _warping = true;
            _cc.enabled = false;
            transform.position = new Vector3(pos.x, transform.position.y, pos.z);
            _cc.enabled = true;
            _warping = false;
            _lastPos = transform.position;
            if (_path != null) _path.MarkDirty();
        }

        /// <summary>建筑变了叫一次，格网下一帧重扫</summary>
        public void RefreshPath() { if (_path != null) _path.MarkDirty(); }

        /// 给界面看的当前状态中文名
        public string StateName()
        {
            switch (Current)
            {
                case CompanionIntent.Follow: return "跟着你";
                case CompanionIntent.Work: return "在据点干活";
                case CompanionIntent.Talk: return "想跟你说话";
                default: return "待着";
            }
        }
    }
}
