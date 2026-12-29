// ============================================================
// 【域】View   【锁】L1 未锁定
// 职责：一只敌人的"身体"——朝玩家走、贴上来咬人、挨打会掉血、血量归零就倒。
// 规矩：这里不许直接改 Player.Health，只能调 b.Combat；伤害数字也由 CombatSystem 给。
// 说明：寻路故意做笨（直线走），碰墙会卡住，等场景有障碍物再上 NavMesh。
//       v0.82：身体换成 CreatureRig（头/身/两腿/两臂），走路摆腿、咬人前扑、死了倒地。
// ============================================================
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Config;
using Game.Core.Events;

namespace Game.View
{
    public class EnemyView : MonoBehaviour
    {
        public EnemyDef Def;
        public Transform Target;

        [Header("贴多近算咬到")]
        public float AttackRange = 1.4f;

        public float Hp { get; private set; }

        const float AttackAnimSeconds = 0.35f;
        const float FallSeconds = 0.6f;

        float _maxHp;
        float _attackTimer;
        float _attackAnim;
        float _flash;
        bool _dead;
        bool _dying;
        float _fallT;

        CreatureRig _rig;
        Renderer[] _renderers;
        Color[] _baseColors;

        public void Init(Transform target, EnemyDef def, Color skin)
        {
            Target = target;
            Def = def;
            _attackTimer = 0.6f;      // 刚出场不要立刻咬

            _maxHp = def != null && def.Hp > 0f ? def.Hp : 50f;
            Hp = _maxHp;

            bool runner = def != null && def.Id == "runner";
            _rig = new CreatureRig();
            _rig.Build(transform, skin, runner ? 1.02f : 0.96f);

            CacheRenderers();
        }

        void CacheRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            if (_renderers == null) return;

            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null)
                    _baseColors[i] = Game.View.Art.MatLib.ColorOf(_renderers[i]);
        }

        /// 挨了一下。返回是否被打死。
        public bool TakeDamage(float damage)
        {
            if (_dead || _dying || damage <= 0f) return false;

            Hp -= damage;
            _flash = 0.12f;

            if (Hp <= 0f) { Die(); return true; }
            return false;
        }

        void Die()
        {
            _dead = true;
            _dying = true;
            _fallT = 0f;

            GameBootstrap b = GameBootstrap.I;
            if (b != null) b.OnEnemyKilled(Def);
            // 不立刻销毁：先倒地 0.6 秒，看着才像"打死了"
        }

        void Update()
        {
            UpdateFlash();

            if (_dying)
            {
                UpdateDying();
                return;
            }

            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Clock == null || Def == null || Target == null)
            {
                if (_rig != null) _rig.Animate(Time.deltaTime, 0f, -1f);
                return;
            }
            if (b.Clock.Paused || b.Player.IsDead)
            {
                if (_rig != null) _rig.Animate(Time.deltaTime, 0f, -1f);
                return;
            }

            Vector3 me = transform.position;
            Vector3 to = Target.position - me;
            to.y = 0f;
            float dist = to.magnitude;

            float move01 = 0f;

            if (dist > 0.001f)
            {
                Vector3 dir = to / dist;

                if (dist > AttackRange && dist <= Def.DetectRange)
                {
                    float step = Def.Speed * Time.deltaTime;
                    if (step > dist - AttackRange) step = dist - AttackRange;

                    if (step > 0f)
                    {
                        Vector3 next = me + dir * step;

                        // 据点围墙是安全的：敌人不进屋，只在外面转
                        if (!b.IsPointInBase(next.x, next.z))
                        {
                            transform.position = next;
                            move01 = 1f;
                        }
                    }
                }

                transform.rotation = Quaternion.LookRotation(dir);
            }

            if (_attackTimer > 0f) _attackTimer -= Time.deltaTime;
            if (_attackAnim > 0f) _attackAnim -= Time.deltaTime;

            if (dist <= AttackRange && _attackTimer <= 0f)
            {
                _attackTimer = Def.AttackInterval > 0.1f ? Def.AttackInterval : 0.1f;
                _attackAnim = AttackAnimSeconds;

                // v1.0.3：同伴在嘴边时有 30% 概率这一口咬同伴，不是永远只咬玩家
                bool bitCompanion = false;
                Companion.CompanionCombat comp = b.Companion != null ? b.Companion.Combat : null;
                if (comp != null)
                {
                    float cd = Vector3.Distance(me, comp.transform.position);
                    if (Companion.CompanionCombat.ShouldBiteCompanion(
                            Random.value, comp.IsAlive && !comp.IsDown, cd, AttackRange))
                    {
                        comp.TakeDamage(b.Combat.DamageOf(Def));
                        EventBus.Publish(new ToastEvent(Def.Name + "咬了同伴"));
                        bitCompanion = true;      // 这一口已经用掉，不再打玩家
                    }
                }

                if (!bitCompanion)
                {
                    int before = (int)b.Player.Health;
                    b.Combat.EnemyHitsPlayer(b.Player, Def);
                    int after = (int)b.Player.Health;

                    // v39：咬一口不只是掉血，还会留外伤（外伤不包会流血、会感染）
                    if (after < before) b.HurtPlayer((before - after) * 0.5f);

                    // 只有真的掉血才提示，免得刷屏
                    if (after < before)
                        EventBus.Publish(new ToastEvent("被" + Def.Name + "咬了 " + (before - after) + " 点血"));
                }
            }

            // 咬人那一下要扑出去：attack01 从 0 走到 1
            float attack01 = -1f;
            if (_attackAnim > 0f)
                attack01 = 1f - (_attackAnim / AttackAnimSeconds);

            _rig.Animate(Time.deltaTime, move01, attack01);
        }

        void UpdateDying()
        {
            _fallT += Time.deltaTime / FallSeconds;
            if (_rig != null)
            {
                _rig.SetFall(_fallT);
                _rig.Animate(Time.deltaTime, 0f, -1f);
            }
            if (_fallT >= 1f) Destroy(gameObject);
        }

        /// 挨打瞬间闪白，给玩家"打中了"的确认
        void UpdateFlash()
        {
            if (_flash <= 0f) return;

            _flash -= Time.deltaTime;

            if (_renderers == null || _baseColors == null) return;
            bool lit = _flash > 0f;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                Game.View.Art.MatLib.Paint(_renderers[i], lit ? Color.white : _baseColors[i]);
            }
        }
    }
}
