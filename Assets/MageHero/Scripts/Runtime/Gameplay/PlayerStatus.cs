using System.Collections.Generic;
using UnityEngine;

namespace MageHero
{
    /// Estados alterados del mago causados por los jefes:
    ///  · Lento (ventisca de arena de Azhar): camina más despacio unos segundos, con arena girando a su alrededor.
    ///  · Congelado (pilar de hielo de Hidrakhan): no puede moverse ni saltar; queda dentro de un bloque de hielo.
    ///    Tras descongelarse tiene unos segundos de inmunidad para que no lo congelen en cadena.
    /// PlayerController lee SpeedMultiplier y Frozen. Se crea solo sobre el mago la primera vez que se usa.
    public class PlayerStatus : MonoBehaviour
    {
        public static PlayerStatus Instance { get; private set; }

        public static float SpeedMultiplier => Instance != null ? Instance.Multiplier : 1f;
        public static bool Frozen => Instance != null && Time.time < Instance.frozenUntil;
        public static bool Slowed => Instance != null && Time.time < Instance.slowUntil;

        float slowUntil, slowFactor = 1f, frozenUntil, freezeImmuneUntil, nextSand;
        GameObject iceBlock;
        readonly List<Material> mats = new List<Material>();

        float Multiplier => Time.time < frozenUntil ? 0f : Time.time < slowUntil ? slowFactor : 1f;

        static PlayerStatus Get()
        {
            if (Instance != null) return Instance;
            var p = GameObject.FindWithTag("Player");
            if (p == null) return null;
            var cc = p.GetComponentInParent<CharacterController>();
            var go = cc != null ? cc.gameObject : p;
            var s = go.GetComponent<PlayerStatus>();
            return s != null ? s : go.AddComponent<PlayerStatus>();
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; foreach (var m in mats) if (m != null) Destroy(m); }

        /// Ralentiza al mago: factor 0.55 = se mueve al 55 % de su velocidad durante 'seconds'.
        public static void Slow(float factor, float seconds)
        {
            var s = Get(); if (s == null) return;
            if (Time.time >= s.slowUntil || factor < s.slowFactor) s.slowFactor = Mathf.Clamp(factor, 0.1f, 1f);
            s.slowUntil = Mathf.Max(s.slowUntil, Time.time + seconds);
            UIManager.Instance?.ShowMessage("¡La arena te frena!", 1.4f);
        }

        /// Congela al mago 'seconds' (si no acaba de descongelarse). Devuelve true si lo congeló.
        public static bool Freeze(float seconds)
        {
            var s = Get(); if (s == null) return false;
            if (Time.time < s.freezeImmuneUntil || Time.time < s.frozenUntil) return false;
            s.frozenUntil = Time.time + seconds;
            s.freezeImmuneUntil = s.frozenUntil + 2.5f;
            s.ShowIce(true);
            var pc = s.GetComponent<PlayerController>(); if (pc != null) pc.ResetMotion();
            GolemAudio.Play("golem_quiebre", s.transform.position, 0.8f, 1.6f);
            UIManager.Instance?.ShowMessage("¡Congelado!", 1.2f);
            return true;
        }

        /// Quita todos los estados (al reaparecer).
        public static void Clear()
        {
            if (Instance == null) return;
            Instance.slowUntil = Instance.frozenUntil = 0f;
            Instance.ShowIce(false);
        }

        void Update()
        {
            if (iceBlock != null && Time.time >= frozenUntil)
            {
                HitFX.Spark(transform.position + Vector3.up * 1f, new Color(0.6f, 0.9f, 1f), 1.3f);
                for (int i = 0; i < 7; i++)
                    DragonFX.IceChip(transform.position + Vector3.up * Random.Range(0.4f, 1.6f), (Random.insideUnitSphere + Vector3.up * 0.7f) * Random.Range(2f, 4f));
                GolemAudio.Play("golem_quiebre", transform.position, 0.6f, 1.9f);
                ShowIce(false);
            }
            if (Time.time < slowUntil && Time.time >= nextSand)
            {
                nextSand = Time.time + 0.12f;
                Vector3 o = Quaternion.Euler(0f, Time.time * 400f, 0f) * Vector3.forward * 0.6f;
                CineGlow.Burst(transform.position + o + Vector3.up * Random.Range(0.2f, 1.4f), new Color(0.95f, 0.75f, 0.45f) * 0.8f, 3, 0.6f, 0.07f, 0.6f, 0.05f);
            }
        }

        void ShowIce(bool on)
        {
            if (!on) { if (iceBlock != null) Destroy(iceBlock); iceBlock = null; return; }
            if (iceBlock != null) return;
            // Encierro de cristales hexagonales inclinados hacia dentro, con niebla fría y destellos de escarcha.
            iceBlock = new GameObject("BloqueDeHielo");
            iceBlock.transform.SetParent(transform, false);
            foreach (var old in mats) if (old != null) Destroy(old);
            mats.Clear();
            DragonFX.IceCluster(iceBlock.transform, 0.62f, 1.9f, 9, mats, Random.Range(0, 99999), hollow: true);
            DragonFX.FrostMist(iceBlock.transform, Vector3.up * 0.1f, 0.7f, 8f, mats);
            DragonFX.Sparkles(iceBlock.transform, Vector3.zero, 0.6f, 1.9f, 10f, mats);
        }
    }
}
