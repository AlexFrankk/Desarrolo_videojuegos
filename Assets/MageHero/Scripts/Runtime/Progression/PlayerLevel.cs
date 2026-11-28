using System;
using UnityEngine;

namespace MageHero
{
    /// Nivel del mago (1-5). Sube automáticamente cada 4 enemigos derrotados (LevelStats.KillsPerPlayerLevel)
    /// o al superar un Reto matemático (ProgressionManager). Al subir: más vida máxima y más daño de hechizo.
    [RequireComponent(typeof(HealthSystem))]
    public class PlayerLevel : MonoBehaviour
    {
        public static PlayerLevel Instance { get; private set; }

        /// Multiplicador de daño que aplica Projectile3D a los hechizos del jugador.
        public static float DamageMultiplier => Instance != null ? LevelStats.PlayerDamageMultiplier(Instance.Level) : 1f;

        [SerializeField, Range(1, 5)] int startLevel = 1;

        public int Level { get; private set; }
        /// Enemigos derrotados desde la última subida por combate (0..3).
        public int KillProgress { get; private set; }
        public bool IsMax => Level >= LevelStats.MaxLevel;
        /// Vida máxima extra ganada derrotando enemigos pequeños (+10 cada uno, con tope según el escenario).
        public float BonusHealth { get; private set; }

        public event Action<int> LeveledUp;     // nuevo nivel
        public event Action Changed;

        HealthSystem health;

        void Awake()
        {
            Instance = this;
            health = GetComponent<HealthSystem>();
            Level = LevelStats.Clamp(startLevel);
        }

        void Start() => ApplyStats(refill: true);
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// Lo llama ProgressionManager por cada enemigo derrotado.
        public void RegisterKill()
        {
            if (IsMax) { KillProgress = 0; Changed?.Invoke(); return; }
            KillProgress++;
            if (KillProgress >= LevelStats.KillsPerPlayerLevel) { KillProgress = 0; LevelUp("por tus victorias"); }
            else Changed?.Invoke();
        }

        /// Recompensa por derrotar a un enemigo pequeño (poliedros, números, magos oscuros): cura un % de la vida
        /// y sube la vida máxima de 10 en 10 (110, 120, ...) hasta el tope que marca la dificultad del escenario.
        public void RewardKill(int enemyLevel)
        {
            float cap = LevelStats.KillBonusHealthCap(LevelStats.ScenarioTier());
            float gained = 0f;
            if (BonusHealth < cap)
            {
                gained = Mathf.Min(LevelStats.KillBonusHealth, cap - BonusHealth);
                BonusHealth += gained;
                ApplyStats(refill: false);
            }
            float heal = health.maxHealth * LevelStats.KillHealPercent(enemyLevel);
            health.Heal(heal + gained);                         // la vida nueva llega llena
            Changed?.Invoke();
            HitFX.Spark(transform.position + Vector3.up * 1.2f, new Color(0.4f, 1f, 0.5f), 1.2f);
            string msg = gained > 0f ? $"+{heal:0} vida  ·  Vida máxima {health.maxHealth:0}" : $"+{heal:0} vida";
            UIManager.Instance?.ShowMessage(msg, 1.6f);
        }

        /// Partida guardada: vuelve al nivel y al progreso de victorias que tenía el mago (con la vida llena).
        public void Restore(int level, int killProgress, float bonusHealth = 0f)
        {
            Level = LevelStats.Clamp(level);
            KillProgress = Mathf.Max(0, killProgress);
            BonusHealth = Mathf.Max(0f, bonusHealth);
            ApplyStats(refill: true);
            Changed?.Invoke();
        }

        /// Sube un nivel (si no está en el máximo). Devuelve false si ya era nivel 5.
        public bool LevelUp(string reason)
        {
            if (IsMax) return false;
            Level++;
            ApplyStats(refill: false);
            health.Heal(health.maxHealth * 0.3f);          // pequeña recompensa de vida al subir
            LeveledUp?.Invoke(Level);
            Changed?.Invoke();
            UIManager.Instance?.ShowMessage($"¡Subiste a Nivel {Level} {reason}!  Vida {health.maxHealth:0} · Daño x{LevelStats.PlayerDamageMultiplier(Level):0.00}", 3.5f);
            return true;
        }

        void ApplyStats(bool refill)
        {
            float ratio = health.Normalized;
            health.SetMaxHealth(LevelStats.PlayerMaxHealth(Level) + BonusHealth, refill);
            if (!refill) health.Heal(Mathf.Max(0f, ratio * health.maxHealth - health.Current));   // conserva el % de vida
        }
    }
}
