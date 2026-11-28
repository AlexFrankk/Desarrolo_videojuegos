using System.Collections.Generic;
using UnityEngine;

namespace MageHero
{
    /// Peligros que dejan las habilidades de los dragones. Todos avisan antes de hacer daño y se comprueban por
    /// distancia (sin físicas), igual que la lava del jefe final.
    ///  · FirePatch: charco de fuego en el suelo (anillo de Azhar). Se puede saltar por encima.
    ///  · Pillar: círculo de aviso y, al rato, una columna vertical de hielo (congela) o de fuego (quema 3–4 s).
    ///    PillarLine los encadena en hilera por el suelo hacia el mago (como los picos de tierra del Gólem).
    ///  · SandGust: ventisca de arena que avanza en cono y ralentiza al mago.
    ///  · Meteors: lluvia de meteoritos en un área pequeña (cada uno marca su sombra roja en el suelo).
    public static class DragonHazards
    {
        internal static Transform Player()
        {
            var p = GameObject.FindWithTag("Player");
            if (p == null) return null;
            var cc = p.GetComponentInParent<CharacterController>();
            return cc != null ? cc.transform : p.transform;
        }

        internal static float FlatDistance(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        public static FirePatch FirePatch(Vector3 pos, float radius, float duration, float damagePerTick)
        {
            var go = new GameObject("FuegoEnElSuelo");
            go.transform.position = pos;
            var f = go.AddComponent<FirePatch>();
            f.Init(radius, duration, damagePerTick);
            return f;
        }

        public static Pillar Pillar(Vector3 pos, bool ice, float radius, float warn, float duration, float damage)
        {
            var go = new GameObject(ice ? "PilarDeHielo" : "ColumnaDeFuego");
            go.transform.position = pos;
            var p = go.AddComponent<Pillar>();
            p.Init(ice, radius, warn, duration, damage);
            return p;
        }

        public static SandGust SandGust(Vector3 from, Vector3 dir, float range, float damage, float slowFactor, float slowSeconds)
        {
            var go = new GameObject("VentiscaDeArena");
            go.transform.position = from;
            var g = go.AddComponent<SandGust>();
            g.Init(dir, range, damage, slowFactor, slowSeconds);
            return g;
        }

        /// Hilera de pilares que brota uno tras otro desde 'from' hacia 'to' (y un poco más allá), con un leve
        /// zigzag. El mago la esquiva apartándose de lado; si pisa el hielo se congela, si pisa el fuego se quema.
        public static void PillarLine(MonoBehaviour host, Vector3 from, Vector3 to, bool ice, float damage)
        {
            host.StartCoroutine(Line(from, to, ice, damage));
        }

        static System.Collections.IEnumerator Line(Vector3 from, Vector3 to, bool ice, float damage)
        {
            Vector3 dir = to - from; dir.y = 0f;
            float len = Mathf.Min(24f, dir.magnitude + 4f);
            if (dir.sqrMagnitude < 0.01f) yield break;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float step = ice ? 1.3f : 1.6f;                // el fuego es más ancho
            float radius = ice ? 0.95f : 1.7f;
            float stay = ice ? 1.8f : 3.5f;                // el fuego se mantiene 3,5 s
            for (float d = 0.8f; d <= len; d += step)
            {
                Vector3 p = from + dir * d + side * Mathf.Sin(d * 1.1f) * 0.4f;
                if (!RuntimeMaterials.Ground(p, out Vector3 gp)) continue;
                Pillar(gp, ice, radius, 0.55f, stay, damage);
                yield return new WaitForSeconds(0.09f);
            }
        }

        /// Lluvia de 'count' meteoritos repartidos en un círculo de 'areaRadius' alrededor de 'center'.
        public static void Meteors(MonoBehaviour host, Vector3 center, int count, float areaRadius, float damage)
        {
            host.StartCoroutine(MeteorRain(center, count, areaRadius, damage));
        }

        static Gradient TrailColors()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.35f), new GradientColorKey(new Color(0.5f, 0.08f, 0.02f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static System.Collections.IEnumerator MeteorRain(Vector3 center, int count, float areaRadius, float damage)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 o = i == 0 ? Vector2.zero : Random.insideUnitCircle * areaRadius;
                Vector3 target = center + new Vector3(o.x, 0f, o.y);
                if (RuntimeMaterials.Ground(target, out Vector3 g)) target = g;
                // Roca basáltica con grietas de lava y funda de fuego; estela que se enfría de amarillo a rojo,
                // chispas y humo detrás. Al chocar deja un cráter humeante con brasas.
                var owner = new GameObject("Meteorito").AddComponent<MaterialOwner>();
                var rock = owner.gameObject;
                var body = DragonFX.MeteorRock(1.1f, owner.mats);
                body.transform.SetParent(rock.transform, false);
                var trail = rock.AddComponent<TrailRenderer>();
                trail.time = 0.55f; trail.startWidth = 1.1f; trail.endWidth = 0f;
                trail.sharedMaterial = DragonFX.Additive(owner.mats, new Color(1f, 1f, 1f));
                trail.colorGradient = TrailColors();
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                DragonFX.Embers(rock.transform, Vector3.zero, 0.4f, 30f, owner.mats);
                DragonFX.SmokePlume(rock.transform, Vector3.zero, 0.5f, 14f, owner.mats);
                var l = rock.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.15f); l.range = 6f; l.intensity = 2.5f; l.shadows = LightShadows.None;
                Vector3 from = target + new Vector3(Random.Range(-4f, 4f), 18f, Random.Range(-4f, 4f));
                var arc = ArcProjectile.Launch(rock, from, target, Random.Range(2.1f, 2.5f), 0f, damage, 1.5f, new Color(1f, 0.5f, 0.15f));   // caen despacio: da tiempo a ver la sombra y apartarse
                arc.Landed += p => DragonFX.MeteorImpact(p, 1.5f);
                GolemAudio.Play("golem_lanzar", target, 0.5f, 1.4f, 0.15f);
                yield return new WaitForSeconds(0.4f);
            }
        }
    }

    /// Charco de fuego: quema al mago cada 0.4 s mientras esté dentro y en el suelo (saltando por encima no quema).
    public class FirePatch : MonoBehaviour
    {
        float radius, until, damage, born;
        Transform player; HealthSystem phs;
        readonly List<Material> mats = new List<Material>();
        Light glow; Transform tongues;
        bool stopped;
        static float nextTick;      // compartido: pisar dos charcos a la vez no duplica el daño

        public void Init(float r, float duration, float dmg)
        {
            radius = r; damage = dmg; born = Time.time; until = Time.time + duration;
            // Suelo chamuscado con brasas, lenguas de fuego que ondulan, llamaradas y chispas.
            DragonFX.GroundMark(transform.position, r * 0.9f, DragonFX.Scorch, duration + 2f, Random.Range(0, 999));
            var coals = new LowPoly();
            for (int i = 0; i < 5; i++)
            {
                Vector2 o = Random.insideUnitCircle * r * 0.8f;
                coals.Paint(Color.white).At(new Vector3(o.x, 0.04f, o.y), Random.rotation, new Vector3(1f, 0.45f, 1f)).Rock(Random.Range(0.08f, 0.16f), i, 0.3f, 0);
            }
            coals.Spawn("Brasas", transform, DragonFX.Additive(mats, new Color(2.2f, 0.6f, 0.12f), 0.8f, 0.6f, 0.6f), default, false);
            tongues = DragonFX.FlameTongues(transform, r * 0.8f, 1.4f, 3, mats);
            DragonFX.Flames(transform, Vector3.up * 0.05f, r, 1.5f, 22f * r, mats);
            DragonFX.Embers(transform, Vector3.up * 0.3f, r, 5f, mats);
            if (Random.value < 0.3f)   // un anillo tiene muchos charcos: basta con unas pocas luces
            { glow = gameObject.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.5f, 0.15f); glow.range = r * 4f; glow.intensity = 2f; glow.shadows = LightShadows.None; }
            player = DragonHazards.Player();
            if (player != null) phs = player.GetComponent<HealthSystem>();
        }

        void Update()
        {
            float left = until - Time.time;
            float k = Mathf.Clamp01(Mathf.Min((Time.time - born) / 0.3f, left / 0.6f));
            if (tongues != null) tongues.localScale = new Vector3(k, Mathf.Max(0.01f, k), k);
            if (glow != null) glow.intensity = 2f * k * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 6f, born));
            if (left <= 0f) { Destroy(gameObject); return; }
            if (left < 0.6f && !stopped)
            {
                stopped = true;
                foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (phs == null || phs.IsDead || Time.time < nextTick) return;
            bool inside = DragonHazards.FlatDistance(player.position, transform.position) <= radius;
            bool onGround = player.position.y < transform.position.y + 0.55f;
            if (!inside || !onGround) return;
            nextTick = Time.time + 0.4f;
            phs.TakeDamage(damage);
            HitFX.Spark(player.position + Vector3.up * 0.4f, new Color(1f, 0.5f, 0.1f), 0.5f);
        }

        void OnDestroy() { foreach (var m in mats) if (m != null) Destroy(m); }
    }

    /// Pilar vertical. Primero un círculo que late en el suelo durante 'warn' segundos (aviso para apartarse);
    /// luego brota la columna:
    ///  · hielo: golpe único al brotar; si atrapa al mago lo congela 1.5 s. El pilar se queda 1.2 s y se rompe.
    ///  · fuego: quema cada 0.4 s mientras el mago esté dentro durante 'duration' (3–4 s).
    public class Pillar : MonoBehaviour
    {
        bool ice, erupted;
        float radius, warnUntil, until, damage, eruptAt;
        Transform player; HealthSystem phs;
        Transform marker, column;
        readonly List<Material> mats = new List<Material>();
        Material markerMat;
        bool stopped;

        Color Main => ice ? new Color(0.6f, 0.9f, 1f) : new Color(1f, 0.45f, 0.1f);
        // Compartidos por todos los pilares: pisar varios a la vez no multiplica el daño.
        static float nextIceHit, nextFireTick;

        public void Init(bool isIce, float r, float warn, float duration, float dmg)
        {
            ice = isIce; radius = r; damage = dmg;
            warnUntil = Time.time + warn;
            until = warnUntil + duration;
            markerMat = RuntimeMaterials.GlowTransparent(new Color(Main.r, Main.g, Main.b, 0.35f)); mats.Add(markerMat);
            marker = RuntimeMaterials.Prim(PrimitiveType.Cylinder, "Aviso", transform, Vector3.up * 0.06f, new Vector3(r * 2f, 0.01f, r * 2f), markerMat, false).transform;
            player = DragonHazards.Player();
            if (player != null) phs = player.GetComponent<HealthSystem>();
            GolemAudio.Play(ice ? "golem_quiebre" : "golem_arrancar", transform.position, 0.45f, ice ? 1.5f : 1.3f, 0.2f);
        }

        void Update()
        {
            if (!erupted)
            {
                float k = 1f - Mathf.Clamp01((warnUntil - Time.time) / 1f);
                var c = markerMat.GetColor("_BaseColor"); c.a = 0.2f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * (6f + 10f * k))); markerMat.SetColor("_BaseColor", c);
                if (Time.time >= warnUntil) Erupt();
                return;
            }
            float age = Time.time - eruptAt;
            float left = until - Time.time;
            float grow = Mathf.Clamp01(age / (ice ? 0.16f : 0.3f));
            if (ice && age > 0.16f) grow += 0.12f * Mathf.Max(0f, 1f - (age - 0.16f) / 0.2f);   // el hielo brota con un pequeño rebote
            float fade = ice ? 1f : Mathf.Clamp01(left / 0.6f);
            if (column != null) column.localScale = new Vector3(fade, Mathf.Max(0.01f, grow) * fade, fade);
            if (!ice && left < 0.6f && !stopped)
            {
                stopped = true;
                foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (left <= 0f)
            {
                if (ice) Shatter();
                Destroy(gameObject);
                return;
            }
            if (phs == null || phs.IsDead || age < 0.1f || !Inside()) return;
            if (ice)
            {
                // Pisar el hielo congela (una vez por segundo como mucho; PlayerStatus evita congelar en cadena).
                if (Time.time < nextIceHit) return;
                nextIceHit = Time.time + 1f;
                phs.TakeDamage(damage);
                PlayerStatus.Freeze(1.5f);
            }
            else
            {
                if (Time.time < nextFireTick) return;
                nextFireTick = Time.time + 0.4f;
                phs.TakeDamage(damage);
                HitFX.Spark(player.position + Vector3.up * 0.6f, Main, 0.5f);
            }
        }

        bool Inside() => player != null && DragonHazards.FlatDistance(player.position, transform.position) <= radius + 0.2f
                         && player.position.y < transform.position.y + 2.4f;

        void Erupt()
        {
            erupted = true; eruptAt = Time.time;
            if (marker != null) marker.gameObject.SetActive(false);
            column = new GameObject("Columna").transform;
            column.SetParent(transform, false);
            column.localScale = new Vector3(1f, 0.01f, 1f);
            float life = until - Time.time;
            if (ice)
            {
                // Racimo de cristales hexagonales, escarcha en el suelo, niebla fría y destellos
                DragonFX.IceCluster(column, radius, 2.3f, 7, mats, Random.Range(0, 99999));
                DragonFX.GroundMark(transform.position, radius * 1.25f, RuntimeMaterials.Toon(new Color(0.82f, 0.93f, 1f)), life + 0.8f, Random.Range(0, 999));
                DragonFX.FrostMist(transform, Vector3.up * 0.15f, radius, 10f, mats);
                DragonFX.Sparkles(transform, Vector3.zero, radius, 2.2f, 8f, mats);
            }
            else
            {
                // Lenguas de fuego que ondulan, llamaradas, chispas, humo y suelo chamuscado
                DragonFX.FlameTongues(column, radius * 0.85f, 2.5f, 5, mats);
                DragonFX.Flames(transform, Vector3.up * 0.1f, radius, 2.6f, 20f * radius, mats);
                DragonFX.Embers(transform, Vector3.up * 0.4f, radius, 10f, mats);
                DragonFX.SmokePlume(transform, Vector3.up * 2.4f, radius * 0.8f, 3.5f, mats);
                DragonFX.GroundMark(transform.position, radius * 0.85f, DragonFX.Scorch, life + 2.5f, Random.Range(0, 999));
            }
            if (Random.value < 0.4f)   // en una hilera no hace falta una luz por pilar
            { var l = gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = Main; l.range = radius * 4f; l.intensity = 3f; l.shadows = LightShadows.None; }
            HitFX.Spark(transform.position + Vector3.up * 0.5f, Main, 1.2f);
            GolemAudio.Play("golem_pilares", transform.position, 0.7f, ice ? 1.4f : 1.1f, 0.15f);
            if (Inside() && phs != null && !phs.IsDead) CameraShake3D.Shake(0.25f, 0.3f);
        }

        /// El hielo se rompe en esquirlas que salen volando.
        void Shatter()
        {
            HitFX.Spark(transform.position + Vector3.up * 1.2f, Main, 1.2f);
            GolemAudio.Play("golem_quiebre", transform.position, 0.6f, 1.8f, 0.1f);
            for (int i = 0; i < 6; i++)
                DragonFX.IceChip(transform.position + Vector3.up * Random.Range(0.4f, 1.8f), (Random.insideUnitSphere + Vector3.up * 0.8f) * Random.Range(2.5f, 4.5f));
        }

        void OnDestroy()
        {
            foreach (var m in mats) if (m != null) Destroy(m);
        }
    }

    /// Ventisca de arena: una nube que avanza en línea recta y se ensancha (cono). Si alcanza al mago le hace
    /// un poco de daño y lo ralentiza unos segundos. Se puede esquivar apartándose de lado.
    public class SandGust : MonoBehaviour
    {
        Vector3 dir, start;
        float range, damage, slowFactor, slowSeconds, nextPuff;
        bool hit;
        Transform player; HealthSystem phs;
        const float Speed = 9f;

        public void Init(Vector3 d, float r, float dmg, float factor, float seconds)
        {
            d.y = 0f; dir = d.normalized; start = transform.position;
            range = r; damage = dmg; slowFactor = factor; slowSeconds = seconds;
            player = DragonHazards.Player();
            if (player != null) phs = player.GetComponent<HealthSystem>();
            GolemAudio.Play("golem_lanzar", start, 0.8f, 0.6f);
        }

        void Update()
        {
            transform.position += dir * Speed * Time.deltaTime;
            float travelled = DragonHazards.FlatDistance(transform.position, start);
            float width = Mathf.Lerp(1.2f, 3.6f, travelled / range);
            if (Time.time >= nextPuff)
            {
                nextPuff = Time.time + 0.05f;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                Vector3 p = transform.position + side * Random.Range(-width, width) + Vector3.up * Random.Range(0.3f, 1.8f);
                CineGlow.Burst(p, new Color(0.95f, 0.75f, 0.45f) * 0.9f, 6, 1.6f, 0.35f + width * 0.12f, 0.7f, 0f);
            }
            if (!hit && phs != null && !phs.IsDead)
            {
                Vector3 to = player.position - transform.position; to.y = 0f;
                float along = Vector3.Dot(to, dir);
                float across = (to - dir * along).magnitude;
                if (Mathf.Abs(along) < 1.2f && across < width)
                {
                    hit = true;
                    phs.TakeDamage(damage);
                    PlayerStatus.Slow(slowFactor, slowSeconds);
                }
            }
            if (travelled >= range) Destroy(gameObject);
        }
    }
}
