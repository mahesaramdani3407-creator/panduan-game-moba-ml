// Contoh Dasar Sistem Pertarungan MOBA (Unity C#)
// Catatan: Pada game multiplayer sungguhan, jalankan seluruh perhitungan
// damage, HP, cooldown, dan penargetan ini di Authoritative Server.

using System.Collections.Generic;
using UnityEngine;

namespace BersatuMOBA.Combat
{
    public enum DamageType { Physical, Magic, True }
    public enum Team { Blue, Red, Neutral }

    [System.Serializable]
    public struct HeroStats
    {
        public float maxHp;
        public float currentHp;
        public float physicalAttack;
        public float magicPower;
        public float armor;
        public float magicResist;
        public float flatPenetration;
        [Range(0f, 1f)] public float percentPenetration;
        [Range(0f, 0.45f)] public float cooldownReduction;
        public float moveSpeed;
    }

    public static class DamageCalculator
    {
        // Konstanta 120 umum dipakai pada game MOBA mobile (seperti MLBB):
        // - Defense 120 mengurangi damage tepat 50%
        // - Defense efektif bisa negatif hingga -60 (amplifikasi damage)
        private const float DefenseConstant = 120f;
        private const float MinEffectiveDefense = -60f;

        public static float CalculateFinalDamage(
            float rawDamage,
            DamageType type,
            float targetDefense,
            float attackerFlatPen = 0f,
            float attackerPercentPen = 0f)
        {
            if (rawDamage <= 0f) return 0f;

            // True damage mengabaikan armor maupun magic resist
            if (type == DamageType.True) return rawDamage;

            float afterFlat = targetDefense - attackerFlatPen;
            float effectiveDefense = afterFlat * (1f - Mathf.Clamp01(attackerPercentPen));
            effectiveDefense = Mathf.Max(MinEffectiveDefense, effectiveDefense);

            float multiplier = DefenseConstant / (DefenseConstant + effectiveDefense);
            return Mathf.Max(1f, Mathf.Round(rawDamage * multiplier));
        }

        public static float ApplyCooldownReduction(float baseCooldown, float cdr)
        {
            float clampedCdr = Mathf.Clamp(cdr, 0f, 0.45f); // Batas maksimal CDR 45%
            return baseCooldown * (1f - clampedCdr);
        }
    }

    public class CombatEntity : MonoBehaviour
    {
        public Team team;
        public bool isHero;
        public HeroStats stats;
        public bool IsAlive => stats.currentHp > 0f;

        // Referensi entity musuh terakhir yang diserang (penting untuk aggro turret)
        public CombatEntity LastDamagedTarget { get; private set; }
        public float LastAttackTime { get; private set; }

        public void DealDamage(CombatEntity target, float rawDamage, DamageType type)
        {
            if (target == null || !target.IsAlive || target.team == team) return;

            float targetDef = type == DamageType.Magic ? target.stats.magicResist : target.stats.armor;
            float finalDamage = DamageCalculator.CalculateFinalDamage(
                rawDamage,
                type,
                targetDef,
                stats.flatPenetration,
                stats.percentPenetration
            );

            target.ReceiveDamage(finalDamage);
            LastDamagedTarget = target;
            LastAttackTime = Time.time;
        }

        public void ReceiveDamage(float amount)
        {
            stats.currentHp = Mathf.Max(0f, stats.currentHp - amount);
            if (!IsAlive)
            {
                OnDeath();
            }
        }

        protected virtual void OnDeath()
        {
            // Di server: berikan Gold & EXP ke penyerang dan sekutu terdekat,
            // lalu mulai timer respawn (hero) atau kembalikan ke Object Pool (minion).
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Prioritas target Turret khas MOBA:
    /// 1. Hero musuh yang baru saja menyerang hero sekutu di sekitar turret.
    /// 2. Minion / non-hero musuh terdekat.
    /// 3. Hero musuh terdekat (jika tidak ada minion).
    /// </summary>
    public class TurretTargeting : MonoBehaviour
    {
        public Team turretTeam;
        public float attackRange = 8.5f;
        public float aggroWindowSeconds = 2.0f;

        public CombatEntity SelectTarget(List<CombatEntity> entitiesInRange)
        {
            CombatEntity aggroHero = null;
            CombatEntity nearestMinion = null;
            CombatEntity nearestHero = null;

            float minMinionDist = float.MaxValue;
            float minHeroDist = float.MaxValue;

            foreach (var entity in entitiesInRange)
            {
                if (entity == null || !entity.IsAlive || entity.team == turretTeam) continue;

                float dist = Vector3.Distance(transform.position, entity.transform.position);
                if (dist > attackRange) continue;

                if (entity.isHero)
                {
                    // Cek apakah hero musuh baru menyerang hero sekutu kita
                    bool attackedAllyHero =
                        entity.LastDamagedTarget != null &&
                        entity.LastDamagedTarget.isHero &&
                        entity.LastDamagedTarget.team == turretTeam &&
                        (Time.time - entity.LastAttackTime) <= aggroWindowSeconds;

                    if (attackedAllyHero)
                    {
                        aggroHero = entity;
                    }
                    else if (dist < minHeroDist)
                    {
                        minHeroDist = dist;
                        nearestHero = entity;
                    }
                }
                else if (dist < minMinionDist)
                {
                    minMinionDist = dist;
                    nearestMinion = entity;
                }
            }

            return aggroHero ?? nearestMinion ?? nearestHero;
        }
    }
}
