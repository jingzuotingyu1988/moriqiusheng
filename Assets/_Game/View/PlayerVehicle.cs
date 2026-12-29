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

        // v1.2.2：开车时人物立绘换成汽车贴图立牌；抛锚换破败图
        GameObject _carGo;
        Game.View.Art.BillboardSprite _carBillboard;
        GameObject _playerVisual;
        int _carState; // 0 隐藏，1 修好，2 破败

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

            UpdateCarVisual(b);
            _lastPos = transform.position;
        }

        void UpdateCarVisual(GameBootstrap b)
        {
            if (_playerVisual == null)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform v = transform.GetChild(i);
                    if (v != null && v.name == "Visual") { _playerVisual = v.gameObject; break; }
                }
            }

            string vid = b.DriveNow != null ? b.DriveNow.VehicleId : "";
            bool showCar = b.Driving && !string.IsNullOrEmpty(vid) && vid != "handcart";
            if (!showCar)
            {
                if (_carState != 0 && _carGo != null) _carGo.SetActive(false);
                _carState = 0;
                if (_playerVisual != null && !_playerVisual.activeSelf) _playerVisual.SetActive(true);
                return;
            }

            EnsureCarVisual();
            if (_playerVisual != null && _playerVisual.activeSelf) _playerVisual.SetActive(false);
            int state = b.DriveStuck ? 2 : 1;
            if (_carState != state)
            {
                _carState = state;
                if (!_carGo.activeSelf) _carGo.SetActive(true);
                _carBillboard.Show(state == 2 ? "Art/Sprites/device_car_broken" : "Art/Sprites/device_car_fixed");
            }
        }

        void EnsureCarVisual()
        {
            if (_carGo != null) return;
            _carGo = new GameObject("CarVisual");
            _carGo.SetActive(false);
            _carGo.transform.SetParent(transform, false);
            _carGo.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            _carBillboard = _carGo.AddComponent<Game.View.Art.BillboardSprite>();
            _carBillboard.Height = 1.8f;
            _carBillboard.ResourcePath = "Art/Sprites/device_car_fixed";
        }

        void OnDisable()
        {
            if (_carGo != null) _carGo.SetActive(false);
            if (_playerVisual != null) _playerVisual.SetActive(true);
            _carState = 0;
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
