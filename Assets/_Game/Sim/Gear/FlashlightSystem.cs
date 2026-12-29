// ============================================================
// 【域】Sim/Gear   【锁】L1 未锁定
// 职责：手电。开关规则、电量消耗、换电池。
// 对外接口：IFlashlightSystem
// 规矩：纯 C#（不许 using UnityEngine）；数值来自 SurvivalConfig。
// 设计：手电不是白送的夜视仪 —— 有电才是光，电池要搜刮，夜里开着电就成了消耗品。
// ============================================================
using System;
using Game.Core.Config;
using Game.Data.Runtime;

namespace Game.Sim.Gear
{
    public interface IFlashlightSystem
    {
        /// 背包里有没有手电
        bool HasLight(Inventory bag);
        float MaxCharge { get; }
        /// 开/关。返回 false 说明开不了，message 写原因
        bool Toggle(PlayerState player, Inventory bag, out string message);
        /// 每 tick 掉电。返回 true 表示这一 tick 刚好耗尽
        bool Tick(PlayerState player, float deltaTime);
        /// 换一节电池
        bool SwapBattery(PlayerState player, Inventory bag, out string message);
    }

    public class FlashlightSystem : IFlashlightSystem
    {
        public const string LightItemId = "flashlight";
        public const string BatteryItemId = "battery";

        readonly SurvivalConfig _cfg;
        readonly float _dayScale;   // v36：一天变长后，每分钟掉电按比例缩

        public FlashlightSystem(SurvivalConfig cfg) : this(cfg, 0f) { }

        public FlashlightSystem(SurvivalConfig cfg, float dayLengthSeconds)
        {
            _cfg = cfg ?? new SurvivalConfig();
            float refDay = _cfg.ReferenceDaySeconds > 0f ? _cfg.ReferenceDaySeconds : 600f;
            float day = dayLengthSeconds > 0f ? dayLengthSeconds : refDay;
            _dayScale = refDay / day;
        }

        public float MaxCharge
        {
            get { return _cfg.FlashlightMaxCharge > 0f ? _cfg.FlashlightMaxCharge : 100f; }
        }

        public bool HasLight(Inventory bag)
        {
            return bag != null && bag.Count(LightItemId) > 0;
        }

        public bool Toggle(PlayerState player, Inventory bag, out string message)
        {
            message = null;
            if (player == null) return false;

            if (!HasLight(bag))
            {
                message = "没有手电，去搜刮或合成一把（塑料1 + 电线1 + 铁片1）";
                return false;
            }

            if (!player.FlashlightOn && player.FlashlightCharge <= 0.5f)
            {
                message = "手电没电了，按 R 换电池";
                return false;
            }

            player.SetFlashlight(!player.FlashlightOn);
            message = player.FlashlightOn
                ? "手电打开（还剩 " + player.FlashlightCharge.ToString("0") + "%）"
                : "手电关掉";
            return true;
        }

        public bool Tick(PlayerState player, float deltaTime)
        {
            if (player == null || !player.FlashlightOn || deltaTime <= 0f) return false;

            float perMinute = _cfg.FlashlightDrainPerMinute;
            if (perMinute <= 0f) return false;

            player.DrainFlashlight(perMinute * (deltaTime / 60f) * _dayScale);

            if (player.FlashlightCharge <= 0f)
            {
                player.SetFlashlight(false);
                return true;
            }
            return false;
        }

        public bool SwapBattery(PlayerState player, Inventory bag, out string message)
        {
            message = null;
            if (player == null || bag == null) return false;

            if (player.FlashlightCharge >= MaxCharge - 0.5f)
            {
                message = "电还是满的，别浪费电池";
                return false;
            }

            if (bag.Count(BatteryItemId) <= 0)
            {
                message = "没有电池（工地车库、超市仓库能搜到）";
                return false;
            }

            if (!bag.TryRemove(BatteryItemId, 1))
            {
                message = "没有电池";
                return false;
            }

            player.ChargeFlashlight(MaxCharge);
            message = "换了一节电池，手电满电";
            return true;
        }
    }
}
