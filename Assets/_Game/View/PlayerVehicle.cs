// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：按 V 上车 / 下车，开车时把移动速度提上去，并按实际跑的公里数交给 Sim 记账。
// 规矩：速度、油、抛锚全来自 GameBootstrap 的开车接口，这里不算任何规则。
// ============================================================
using UnityEngine;
using Game.Control;
using Game.Core.Bootstrap;
using Game.Core.Events;

namespace Game.View
{
    [RequireComponent(typeof(PlayerMover))]
    public class PlayerVehicle : MonoBehaviour
    {
        /// 每跑这么远跟 Sim 报一次账（太频繁会让磨损算得很碎）
        public float ReportEveryKm = 0.5f;

        PlayerMover _mover;
        GameBootstrap _game;
        float _walkBackup = -1f;
        float _sprintBackup = -1f;
        float _pendingKm;
        Vector3 _lastPos;

        void Awake()
        {
            _mover = GetComponent<PlayerMover>();
            _game = GameBootstrap.I;
            _lastPos = transform.position;
        }

        void Update()
        {
            var b = GameBootstrap.I;
            if (b == null) return;
            if (b.Clock != null && b.Clock.Paused) return;

            if (InputReader.CarDown) ToggleCar(b);

            if (b.Driving)
            {
                // 抛锚了就只能慢慢挪（走路速度）
                float wish = b.DriveStuck ? GetWalkBackup() : b.DriveSpeedMps;
                _mover.WalkSpeed = wish;
                _mover.SprintSpeed = wish;

                float d = Vector3.Distance(transform.position, _lastPos);
                if (d > 0.001f && !b.DriveStuck)
                {
                    _pendingKm += d / 1000f;
                    if (_pendingKm >= ReportEveryKm)
                    {
                        string msg = b.DriveRun(_pendingKm, Random.value);
                        _pendingKm = 0f;
                        if (!string.IsNullOrEmpty(msg))
                        {
                            EventBus.Publish(new ToastEvent(msg));
                            Debug.Log("[开车] " + msg);
                        }
                    }
                }
            }
            else RestoreWalk();

            _lastPos = transform.position;
        }

        void ToggleCar(GameBootstrap b)
        {
            string res;
            if (b.Driving)
            {
                res = b.DriveDown();
                RestoreWalk();
            }
            else
            {
                string id = "";
                var owned = b.Vehicles != null ? b.Vehicles.SaveOwned() : null;
                if (owned != null && owned.Count > 0) id = owned[0];
                if (string.IsNullOrEmpty(id)) { EventBus.Publish(new ToastEvent("你还没有车——先在工作台造一辆")); return; }
                res = b.DriveUp(id);
            }
            if (!string.IsNullOrEmpty(res))
            {
                EventBus.Publish(new ToastEvent(res));
                Debug.Log("[开车] " + res);
            }
        }

        float GetWalkBackup()
        {
            if (_walkBackup < 0f) _walkBackup = _mover.WalkSpeed;
            return _walkBackup;
        }

        void RestoreWalk()
        {
            if (_walkBackup > 0f) { _mover.WalkSpeed = _walkBackup; }
            if (_sprintBackup > 0f) { _mover.SprintSpeed = _sprintBackup; }
            _walkBackup = -1f;
            _sprintBackup = -1f;
        }

        void OnEnable()
        {
            if (_mover != null && _walkBackup < 0f) { _walkBackup = _mover.WalkSpeed; _sprintBackup = _mover.SprintSpeed; }
        }
    }
}
