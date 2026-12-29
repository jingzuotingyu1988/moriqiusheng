// ============================================================
// 【域】Data/Runtime   【锁】L1 未锁定
// 职责：玩家五项数值（四项生存 + 血量）。只有这里能改数值，别的系统只能读 + 发事件。
// 纯 C#，不引用 UnityEngine。
// ============================================================
using Game.Core.Events;

namespace Game.Data.Runtime
{
    public class PlayerState
    {
        public const float MaxHealth = 100f;

        public float Hunger = 100f;
        public float Thirst = 100f;
        public float Warmth = 100f;
        public float Stamina = 100f;
        public float Health = MaxHealth;

        // v39：外伤 / 感染（0–100）。外伤不处理会流血、会烂成感染，感染重了直接要命。
        public float Wound;
        public float Infection;

        // v0.59：骨折（0–100，越重越背不动、越走不快）/ 发烧（0–100，烧久了自己掉血）
        public float Fracture;
        public float Fever;

        // 手电：开关 + 电量（0–100）。光不是白给的，电池要搜刮。
        public bool FlashlightOn { get; private set; }
        public float FlashlightCharge = 100f;

        public bool IsDead { get; private set; }

        public void SetFlashlight(bool on)
        {
            FlashlightOn = on;
            EventBus.Publish(new FlashlightChangedEvent(FlashlightOn, FlashlightCharge));
        }

        public void DrainFlashlight(float amount)
        {
            if (amount <= 0f) return;
            FlashlightCharge -= amount;
            if (FlashlightCharge < 0f) FlashlightCharge = 0f;
            EventBus.Publish(new FlashlightChangedEvent(FlashlightOn, FlashlightCharge));
        }

        public void ChargeFlashlight(float amount)
        {
            if (amount <= 0f) return;
            FlashlightCharge = amount > 100f ? 100f : amount;
            EventBus.Publish(new FlashlightChangedEvent(FlashlightOn, FlashlightCharge));
        }

        public void RestoreFlashlight(bool on, float charge)
        {
            FlashlightOn = on;
            FlashlightCharge = charge < 0f ? 0f : (charge > 100f ? 100f : charge);
            EventBus.Publish(new FlashlightChangedEvent(FlashlightOn, FlashlightCharge));
        }

        public void Apply(float dHunger, float dThirst, float dWarmth, float dStamina)
        {
            if (IsDead) return;

            Hunger = Clamp(Hunger + dHunger);
            Thirst = Clamp(Thirst + dThirst);
            Warmth = Clamp(Warmth + dWarmth);
            Stamina = Clamp(Stamina + dStamina);

            EventBus.Publish(new SurvivalChangedEvent(Hunger, Thirst, Warmth, Stamina));

            if (Hunger <= 0f || Thirst <= 0f || Warmth <= 0f)
            {
                IsDead = true;
                EventBus.Publish(new PlayerDiedEvent());
            }
        }

        /// 受外伤（敌人咬、摔、陷阱都走这里）。只有正数才算伤害。
        public void Damage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            Health = Clamp(Health - amount);
            EventBus.Publish(new HealthChangedEvent(Health, MaxHealth));

            if (Health <= 0f)
            {
                IsDead = true;
                EventBus.Publish(new PlayerDiedEvent());
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            Health = Clamp(Health + amount);
            EventBus.Publish(new HealthChangedEvent(Health, MaxHealth));
        }

        /// 改外伤（只给 InjurySystem / 吃药走这里，别处别直接改）
        public void SetWound(float value)
        {
            Wound = Clamp(value);
        }

        /// 改感染
        public void SetInfection(float value)
        {
            Infection = Clamp(value);
        }

        /// v0.59：改骨折
        public void SetFracture(float value)
        {
            Fracture = Clamp(value);
        }

        /// v0.59：改发烧
        public void SetFever(float value)
        {
            Fever = Clamp(value);
        }

        public void Restore(float hunger, float thirst, float warmth, float stamina, float health)
        {
            Restore(hunger, thirst, warmth, stamina, health, Wound, Infection, Fracture, Fever);
        }

        public void Restore(float hunger, float thirst, float warmth, float stamina, float health,
                            float wound, float infection)
        {
            Restore(hunger, thirst, warmth, stamina, health, wound, infection, Fracture, Fever);
        }

        public void Restore(float hunger, float thirst, float warmth, float stamina, float health,
                            float wound, float infection, float fracture, float fever)
        {
            Restore(hunger, thirst, warmth, stamina, health, wound, infection, fracture, fever, true);
        }

        void Restore(float hunger, float thirst, float warmth, float stamina, float health,
                     float wound, float infection, float fracture, float fever, bool _)
        {
            Hunger = Clamp(hunger);
            Thirst = Clamp(thirst);
            Warmth = Clamp(warmth);
            Stamina = Clamp(stamina);
            Health = Clamp(health);
            Wound = Clamp(wound);
            Infection = Clamp(infection);
            Fracture = Clamp(fracture);
            Fever = Clamp(fever);
            IsDead = Hunger <= 0f || Thirst <= 0f || Warmth <= 0f || Health <= 0f;
            EventBus.Publish(new HealthChangedEvent(Health, MaxHealth));
        }

        static float Clamp(float v)
        {
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
        }
    }
}
