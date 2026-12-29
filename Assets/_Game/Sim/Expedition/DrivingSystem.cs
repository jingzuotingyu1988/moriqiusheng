// ============================================================
// 【域】Sim/Expedition   【锁】L1 未锁定
// 职责：一次"自己开车出去"的会话：跑了多少公里、还剩几份油、抛没抛锚。
//       里程与消耗件磨损不在这里算，统一交给 IVehicleServiceSystem.RunTrip。
// ============================================================
using System;

namespace Game.Sim.Expedition
{
    public class DriveSession
    {
        public string VehicleId;
        public string VehicleName;
        public int TankLeft;
        public float Km;
        public float FuelOwed;      // 攒够 1 就扣 1 份油
        public bool Stuck;          // 抛锚 / 没油
        public string StuckReason;
        public float SpeedMps = DrivingRules.WalkSpeedMps;
    }

    public interface IDrivingSystem
    {
        DriveSession Start(string vehicleId, string vehicleName, int tankUnits);
        /// 跑一段：返回这一段的提示（抛锚/没油时非空）
        string Run(DriveSession s, float km, float fuelPerKm, float breakdownPerKm, Func<float> rnd);
    }

    public class DrivingSystem : IDrivingSystem
    {
        public DriveSession Start(string vehicleId, string vehicleName, int tankUnits)
        {
            var s = new DriveSession
            {
                VehicleId = vehicleId,
                VehicleName = vehicleName,
                TankLeft = tankUnits < 0 ? 0 : tankUnits,
                Km = 0f,
                FuelOwed = 0f,
                Stuck = false
            };
            if (s.TankLeft <= 0) { s.Stuck = true; s.StuckReason = "油箱空的"; }
            return s;
        }

        public string Run(DriveSession s, float km, float fuelPerKm, float breakdownPerKm, Func<float> rnd)
        {
            if (s == null) return "";
            if (s.Stuck) return s.StuckReason;
            if (km <= 0f) return "";

            s.Km += km;

            // 油：按公里攒，每攒够一份扣一份；扣不出来就是没油
            if (fuelPerKm > 0f)
            {
                s.FuelOwed += km * fuelPerKm;
                while (s.FuelOwed >= 1f)
                {
                    if (s.TankLeft <= 0)
                    {
                        s.Stuck = true;
                        s.StuckReason = "没油了，车停在路上";
                        return "没油了——这趟开回不去了，得走着回来（" + s.Km.ToString("0.#") + " 公里）";
                    }
                    s.TankLeft--;
                    s.FuelOwed -= 1f;
                }
            }

            // 抛锚：每公里掷一次
            if (breakdownPerKm > 0f && rnd != null && rnd() < breakdownPerKm)
            {
                s.Stuck = true;
                s.StuckReason = "抛锚";
                return "车抛锚了（跑了 " + s.Km.ToString("0.#") + " 公里）——按 E 下车，回去叫修车铺拖";
            }
            return "";
        }
    }
}
