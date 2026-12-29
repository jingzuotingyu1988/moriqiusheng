// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：玩家移动 + 重力 + 转身。用 CharacterController，不做刚体物理。
// 规矩：本文件只负责"怎么走"，不负责"能不能走"（体力、负重判定由 Sim 域给结论）。
// ============================================================
using UnityEngine;
using Game.Control;
using Game.Core.Bootstrap;
using Game.Sim.Water;

namespace Game.View
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMover : MonoBehaviour
    {
        [Header("移动速度（米/秒）")]
        public float WalkSpeed = 3.5f;
        public float SprintSpeed = 6.5f;

        [Header("重力")]
        public float Gravity = -22f;

        [Header("转身速度")]
        public float TurnSpeed = 12f;

        [Header("跑步每秒消耗体力")]
        public float SprintStaminaCost = 4f;

        [Header("体力低于多少不能再跑")]
        public float SprintStaminaFloor = 5f;

        CharacterController _cc;
        GameBootstrap _game;
        float _vy;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _game = GameBootstrap.I;
        }

        void Update()
        {
            if (_cc == null) return;
            if (_game != null && _game.Clock != null && _game.Clock.Paused) return;

            Vector2 input = InputReader.Move;
            Vector3 dir = new Vector3(input.x, 0f, input.y);
            if (dir.sqrMagnitude > 1f) dir = dir.normalized;

            bool canSprint = _game == null || _game.Player.Stamina > SprintStaminaFloor;
            // v31：推着车跑不动
            if (canSprint && _game != null && _game.BagGear != null && !_game.BagGear.CanSprint(_game.CartOut)) canSprint = false;
            bool sprinting = InputReader.Sprint && canSprint && dir.sqrMagnitude > 0.01f;

            if (sprinting && _game != null)
            {
                _game.Player.Apply(0f, 0f, 0f, -SprintStaminaCost * Time.deltaTime);
                // v1.3.0 水A3：跑步额外扣口渴（数值走 water.json）
                if (_game.Water != null)
                    _game.Water.ApplyActivityThirst(_game.Player, WaterActivity.Sprint, Time.deltaTime);
            }

            float speed = sprinting ? SprintSpeed : WalkSpeed;

            // v31：推车走路慢一截
            if (_game != null && _game.BagGear != null && _game.CartOut) speed *= _game.BagGear.WalkFactor(true);

            // v0.59：腿断了就走不快（最重少三成半），跑也跑不起来
            if (_game != null && _game.Player != null && _game.Player.Fracture > 0.5f)
                speed *= Game.Sim.Survival.InjuryRules.MoveMul(_game.Player.Fracture);

            // 贴地
            if (_cc.isGrounded && _vy < 0f) _vy = -2f;
            _vy += Gravity * Time.deltaTime;

            Vector3 motion = dir * speed + Vector3.up * _vy;

            // v1.2.8 K1：地图空气墙——玩家和车共用本脚本，到地面四边直接拦住
            Vector3 before = transform.position;
            Vector3 next = before + motion * Time.deltaTime;
            if (RegionWorld.I != null)
                next = RegionWorld.ClampToGround(next, _cc.radius + 0.05f);
            _cc.Move(next - before);

            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, want, TurnSpeed * Time.deltaTime);
            }
        }
    }
}
