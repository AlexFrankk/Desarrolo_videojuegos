using System.Collections.Generic;
using UnityEngine;

namespace MageHero
{
    /// Efectos visuales detallados de las habilidades de los dragones (todo por código, sin texturas):
    ///  · Fuego: lenguas de llama facetadas que ondulan (núcleo amarillo blanco + capa naranja con brillo en el
    ///    contorno), llamaradas de partículas que pasan de blanco a naranja y rojo, chispas que suben en espiral,
    ///    humo oscuro encima y suelo chamuscado con brasas.
    ///  · Hielo: cristales hexagonales con punta (cuerpo opaco facetado azul pálido + funda que brilla en los
    ///    bordes), escarcha en el suelo, niebla fría que se arrastra y destellos de nieve.
    ///  · Meteorito: roca basáltica con grietas de lava, funda de fuego, estela con humo y chispas, y al chocar
    ///    un cráter humeante con brasas y trozos de roca que salen volando.
    /// Los materiales creados se registran en la lista que se pasa, para destruirlos junto con el efecto.
    public static class DragonFX
    {
        static Material smokeBase;

        // ------------------------------------------------------------------ materiales
        public static Material Additive(List<Material> owned, Color hdr, float fresnel = 0f, float core = 1f, float flicker = 0f)
        {
            var m = CineGlow.Make(hdr, fresnel, core, flicker);
            owned?.Add(m);
            return m;
        }

        static Material ParticleAdditive(List<Material> owned)
        {
            var m = CineGlow.Make(Color.white, 0f, 1f, 0f, CineGlow.SoftDot);
            owned?.Add(m);
            return m;
        }

        /// Humo: punto suave con mezcla alfa normal (oscurece, no brilla). Sprites/Default siempre está en el build.
        static Material Smoke(List<Material> owned)
        {
            if (smokeBase == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh == null) return null;
                smokeBase = new Material(sh) { name = "humo_particula" };
            }
            var m = new Material(smokeBase) { mainTexture = CineGlow.SoftDot };
            owned?.Add(m);
            return m;
        }

        /// Hielo opaco facetado (sombreado toon con detalle suave).
        static Material IceSolid(List<Material> owned)
        {
            var m = DetailMaterials.Stone(4f, 0f);
            m.SetFloat("_DetailStrength", 0.18f);
            if (m.HasProperty("_RimAmount")) { m.SetFloat("_RimAmount", 0.6f); m.SetColor("_RimColor", new Color(0.85f, 0.97f, 1f)); }
            owned?.Add(m);
            return m;
        }

        // ------------------------------------------------------------------ partículas
        static ParticleSystem MakeSystem(string name, Transform parent, Vector3 localPos, Material mat, int max = 300)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startColor = Color.white;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Gradient Grad(Color[] cols, float[] colT, float[] alphas, float[] alphaT)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[cols.Length];
            for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], colT[i]);
            var ak = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i], alphaT[i]);
            g.SetKeys(ck, ak);
            return g;
        }

        static void Turbulence(ParticleSystem ps, float strength, float freq)
        {
            var n = ps.noise; n.enabled = true; n.strength = strength; n.frequency = freq; n.scrollSpeed = 0.8f; n.quality = ParticleSystemNoiseQuality.Medium;
        }

        static void Disc(ParticleSystem ps, float radius)
        {
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius; sh.rotation = new Vector3(-90f, 0f, 0f);
            sh.radiusThickness = 1f;
        }

        /// Llamaradas: lenguas de partículas que suben, se encogen y pasan de blanco amarillo a naranja y rojo.
        public static ParticleSystem Flames(Transform parent, Vector3 localPos, float radius, float height, float rate, List<Material> owned)
        {
            var ps = MakeSystem("Llamaradas", parent, localPos, ParticleAdditive(owned));
            var main = ps.main;
            float life = Mathf.Lerp(0.45f, 0.8f, Mathf.Clamp01(height / 3f));
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f * radius + 0.25f, 0.8f * radius + 0.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -height * 0.9f;
            var em = ps.emission; em.rateOverTime = rate;
            Disc(ps, radius * 0.75f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad(new[] { new Color(1f, 0.85f, 0.55f), new Color(1f, 0.55f, 0.12f), new Color(0.9f, 0.25f, 0.04f), new Color(0.4f, 0.05f, 0.02f) },
                             new[] { 0f, 0.25f, 0.6f, 1f }, new[] { 0f, 0.55f, 0.45f, 0f }, new[] { 0f, 0.1f, 0.55f, 1f });
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            Turbulence(ps, 0.6f, 1.6f);
            ps.GetComponent<ParticleSystemRenderer>().sortingFudge = -2f;
            ps.Play();
            return ps;
        }

        /// Chispas: puntos pequeños y brillantes que suben en espiral y se apagan.
        public static ParticleSystem Embers(Transform parent, Vector3 localPos, float radius, float rate, List<Material> owned, Color? tint = null)
        {
            var ps = MakeSystem("Chispas", parent, localPos, ParticleAdditive(owned), 200);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.gravityModifier = -0.25f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = radius * 0.7f; sh.rotation = new Vector3(-90f, 0f, 0f);
            Color c = tint ?? new Color(1f, 0.6f, 0.15f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad(new[] { Color.white, c, c * 0.6f }, new[] { 0f, 0.3f, 1f }, new[] { 0f, 1f, 0f }, new[] { 0f, 0.1f, 1f });
            Turbulence(ps, 1.2f, 0.9f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.5f;
            ps.Play();
            return ps;
        }

        /// Humo oscuro que sale por encima de las llamas, se ensancha y se deshace.
        public static ParticleSystem SmokePlume(Transform parent, Vector3 localPos, float radius, float rate, List<Material> owned)
        {
            var mat = Smoke(owned);
            if (mat == null) return null;
            var ps = MakeSystem("Humo", parent, localPos, mat, 120);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f * radius + 0.3f, 1.1f * radius + 0.4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.12f;
            var em = ps.emission; em.rateOverTime = rate;
            Disc(ps, radius * 0.6f);
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad(new[] { new Color(0.3f, 0.2f, 0.14f), new Color(0.16f, 0.13f, 0.12f), new Color(0.32f, 0.3f, 0.29f) },
                             new[] { 0f, 0.4f, 1f }, new[] { 0f, 0.5f, 0f }, new[] { 0f, 0.25f, 1f });
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.8f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            Turbulence(ps, 0.4f, 0.5f);
            ps.GetComponent<ParticleSystemRenderer>().sortingFudge = 2f;
            ps.Play();
            return ps;
        }

        /// Niebla fría que se arrastra pegada al suelo y destellos de escarcha.
        public static ParticleSystem FrostMist(Transform parent, Vector3 localPos, float radius, float rate, List<Material> owned)
        {
            var ps = MakeSystem("NieblaFria", parent, localPos, ParticleAdditive(owned), 150);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f * radius + 0.3f, radius + 0.5f);
            main.gravityModifier = 0.02f;
            var em = ps.emission; em.rateOverTime = rate;
            Disc(ps, radius);
            var sh = ps.shape; sh.rotation = new Vector3(-90f, 0f, 0f); sh.arc = 360f;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad(new[] { new Color(0.55f, 0.75f, 0.9f), new Color(0.3f, 0.45f, 0.6f) }, new[] { 0f, 1f },
                             new[] { 0f, 0.35f, 0f }, new[] { 0f, 0.3f, 1f });
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.radial = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.15f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ps.Play();
            return ps;
        }

        public static ParticleSystem Sparkles(Transform parent, Vector3 localPos, float radius, float height, float rate, List<Material> owned)
        {
            var ps = MakeSystem("Destellos", parent, localPos, ParticleAdditive(owned), 80);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(radius * 1.6f, height, radius * 1.6f); sh.position = Vector3.up * height * 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Grad(new[] { Color.white, new Color(0.6f, 0.9f, 1.4f) }, new[] { 0f, 1f }, new[] { 0f, 1f, 0f }, new[] { 0f, 0.2f, 1f });
            ps.Play();
            return ps;
        }

        // ------------------------------------------------------------------ mallas
        /// Lenguas de llama: conos facetados doblados que ondulan (FlameFlicker los anima).
        public static Transform FlameTongues(Transform parent, float radius, float height, int count, List<Material> owned)
        {
            var root = new GameObject("LenguasDeFuego").transform;
            root.SetParent(parent, false);
            var outer = Additive(owned, new Color(1.5f, 0.38f, 0.06f), 1.8f, 0.18f, 0.3f);
            var inner = Additive(owned, new Color(1.4f, 0.85f, 0.25f), 1.4f, 0.35f, 0.2f);
            var fl = root.gameObject.AddComponent<FlameFlicker>();
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * 360f + Random.Range(-20f, 20f);
                float d = i == 0 ? 0f : Random.Range(0.25f, 0.75f) * radius;
                float h = height * (i == 0 ? 1f : Random.Range(0.45f, 0.85f));
                float w = (i == 0 ? 0.55f : Random.Range(0.3f, 0.45f)) * radius;
                var pivot = new GameObject("Lengua").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = Quaternion.Euler(0f, a, 0f) * Vector3.forward * d;
                pivot.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                Tongue(w, h, Random.Range(0, 999)).Spawn("Capa", pivot, outer, default, false);
                Tongue(w * 0.55f, h * 0.7f, Random.Range(0, 999)).Spawn("Nucleo", pivot, inner, default, false);
                fl.Add(pivot, h);
            }
            return root;
        }

        /// Un cono de 5 lados en 3 tramos que se tuerce y se dobla: parece una lengua de fuego.
        static LowPoly Tongue(float w, float h, int seed)
        {
            var lp = new LowPoly().Paint(Color.white);
            var rng = new System.Random(seed);
            float twist = 0.3f;
            float[] rs = { w, w * 0.85f, w * 0.45f, 0f };
            float[] ys = { 0f, h * 0.3f, h * 0.65f, h };
            Vector3 lean = Vector3.zero;
            for (int k = 0; k < 3; k++)
            {
                Vector3 nextLean = lean + new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * w * 0.5f;
                lp.At(new Vector3(lean.x, ys[k], lean.z), Quaternion.Euler(0f, k * 25f, 0f), Vector3.one)
                  .Prism(5, rs[k], rs[k + 1], ys[k + 1] - ys[k], false, twist);
                lean = nextLean;
            }
            lp.Reset();
            return lp;
        }

        /// Racimo de cristales de hielo hexagonales con punta, desde el centro hacia fuera.
        public static Transform IceCluster(Transform parent, float radius, float height, int count, List<Material> owned, int seed, bool hollow = false)
        {
            var root = new GameObject("Cristales").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(seed);
            var solid = new LowPoly();
            var shell = new LowPoly();
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Mathf.Max(1, count - 1);
                float a = (float)rng.NextDouble() * 360f;
                bool center = i == 0 && !hollow;
                if (hollow) a = i / (float)count * 360f + (float)rng.NextDouble() * 25f;
                float d = center ? 0f : hollow ? (0.75f + 0.25f * (float)rng.NextDouble()) * radius : (0.2f + 0.6f * (float)rng.NextDouble()) * radius;
                Vector3 basePos = Quaternion.Euler(0f, a, 0f) * Vector3.forward * d;
                float tilt = center ? 4f : hollow ? -(6f + 10f * (float)rng.NextDouble()) : 10f + 22f * (d / radius);   // encierro: inclinados hacia dentro
                Quaternion rot = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(tilt, 0f, 0f);
                float len = height * (center ? 1f : hollow ? 0.7f + 0.3f * (float)rng.NextDouble() : 0.45f + 0.45f * (float)rng.NextDouble());
                float r = radius * (center ? 0.32f : hollow ? 0.28f + 0.1f * (float)rng.NextDouble() : 0.14f + 0.12f * (float)rng.NextDouble());
                Color col = Color.Lerp(new Color(0.62f, 0.85f, 0.98f), new Color(0.9f, 0.97f, 1f), (float)rng.NextDouble());
                Crystal(solid, basePos, rot, r, len, col, Color.Lerp(col, Color.white, 0.5f));
                Crystal(shell, basePos, rot, r * 1.12f, len * 1.04f, Color.white, Color.white);
            }
            solid.Spawn("Hielo", root, IceSolid(owned), default, true);
            shell.Spawn("Brillo", root, Additive(owned, new Color(0.35f, 0.75f, 1.3f), 2.2f, 0.06f, 0.1f), default, false);
            return root;
        }

        static void Crystal(LowPoly lp, Vector3 basePos, Quaternion rot, float r, float len, Color body, Color tip)
        {
            float bodyLen = len * 0.72f;
            lp.Paint(body).At(basePos - rot * Vector3.up * 0.2f, rot, Vector3.one).Prism(6, r * 0.9f, r, bodyLen + 0.2f, false, 0f);
            lp.Paint(tip).At(basePos + rot * Vector3.up * bodyLen, rot, Vector3.one).Prism(6, r, 0f, len - bodyLen, false, 0f);
            lp.Reset();
        }

        /// Arena quemada (parda oscura, sin llegar a negro).
        public static Material Scorch => RuntimeMaterials.Toon(new Color(0.38f, 0.25f, 0.17f));

        static Material iceChipMat;
        /// Esquirla de hielo que sale volando (al romperse un pilar o el bloque del mago).
        public static void IceChip(Vector3 at, Vector3 velocity)
        {
            if (iceChipMat == null) iceChipMat = IceSolid(null);
            var lp = new LowPoly();
            float r = Random.Range(0.05f, 0.11f);
            Crystal(lp, Vector3.zero, Quaternion.identity, r, r * 4f, new Color(0.75f, 0.92f, 1f), Color.white);
            var go = lp.Spawn("EsquirlaHielo", null, iceChipMat, at, false);
            go.transform.rotation = Random.rotation;
            Debris.Spawn(go, velocity, Random.insideUnitSphere * 600f, 1.6f, r);
        }

        /// Mancha en el suelo (escarcha o quemadura): roca muy aplastada que al final se hunde y desaparece.
        public static GameObject GroundMark(Vector3 at, float radius, Material mat, float life, int seed)
        {
            var lp = new LowPoly().Paint(Color.white);
            lp.At(Vector3.zero, Quaternion.identity, new Vector3(1f, 0.06f, 1f)).Rock(radius, seed, 0.3f, 1);
            var go = lp.Spawn("MarcaSuelo", null, mat, at + Vector3.up * 0.02f, false);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.AddComponent<SinkAway>().Init(life, 0.25f);
            return go;
        }

        /// Roca de meteorito: basalto oscuro con grietas de lava brillantes y una funda de fuego.
        public static GameObject MeteorRock(float size, List<Material> owned)
        {
            var rock = new GameObject("Meteorito");
            var stone = DetailMaterials.Stone(3.5f, 0f);
            stone.SetFloat("_Damage", 1f);
            if (stone.HasProperty("_VeinGlow")) stone.SetFloat("_VeinGlow", 2.2f);
            if (stone.HasProperty("_VeinColor")) stone.SetColor("_VeinColor", new Color(1f, 0.45f, 0.08f));
            owned.Add(stone);
            var lp = new LowPoly().Paint(new Color(0.24f, 0.17f, 0.14f));
            lp.Rock(size * 0.5f, Random.Range(0, 99999), 0.3f, 1);
            lp.Spawn("Basalto", rock.transform, stone, default, false);
            var shell = new LowPoly().Paint(Color.white);
            shell.Rock(size * 0.68f, Random.Range(0, 99999), 0.25f, 1);
            shell.Spawn("Funda", rock.transform, Additive(owned, new Color(2.4f, 0.75f, 0.15f), 1.8f, 0.1f, 0.5f), default, false);
            return rock;
        }

        /// Al chocar un meteorito: cráter chamuscado con brasas, llamas que se apagan, humo y esquirlas de roca.
        public static void MeteorImpact(Vector3 at, float radius)
        {
            var owned = new List<Material>();
            var go = new GameObject("Crater");
            go.transform.position = at;
            GroundMark(at, radius * 0.9f, Scorch, 4.5f, Random.Range(0, 999));
            var coals = new LowPoly();
            for (int i = 0; i < 7; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius * 0.8f;
                coals.Paint(Color.white).At(new Vector3(o.x, 0.05f, o.y), Random.rotation, new Vector3(1f, 0.5f, 1f)).Rock(Random.Range(0.08f, 0.18f), i, 0.3f, 0);
            }
            coals.Spawn("Brasas", go.transform, Additive(owned, new Color(2.2f, 0.6f, 0.12f), 0.8f, 0.6f, 0.6f), default, false);
            var flames = Flames(go.transform, Vector3.up * 0.1f, radius * 0.6f, 1.4f, 30f, owned);
            var smoke = SmokePlume(go.transform, Vector3.up * 0.6f, radius * 0.5f, 6f, owned);
            Embers(go.transform, Vector3.up * 0.2f, radius * 0.5f, 20f, owned);
            for (int i = 0; i < 6; i++)
            {
                Vector3 v = (Random.insideUnitSphere + Vector3.up * 1.6f) * Random.Range(3f, 6f);
                Debris.Chip(at + Vector3.up * 0.3f, v, Random.Range(0.08f, 0.18f), new Color(0.25f, 0.18f, 0.15f), 2.5f);
            }
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.5f, 0.15f); l.range = radius * 4f; l.intensity = 2.5f; l.shadows = LightShadows.None;
            go.AddComponent<FadeOutFX>().Init(1.6f, 1.2f, owned, l);
        }
    }

    /// Destruye los materiales propios de un efecto cuando se destruye el objeto.
    public class MaterialOwner : MonoBehaviour
    {
        public readonly List<Material> mats = new List<Material>();
        void OnDestroy() { foreach (var m in mats) if (m != null) Destroy(m); }
    }

    /// Anima las lenguas de fuego: cada una se estira, encoge y se mece con su propio ritmo.
    public class FlameFlicker : MonoBehaviour
    {
        readonly List<Transform> tongues = new List<Transform>();
        readonly List<float> phase = new List<float>();
        public float grow = 1f;           // 0..1 (lo usa quien crea el fuego para encenderlo / apagarlo)

        public void Add(Transform t, float h) { tongues.Add(t); phase.Add(Random.value * 10f); }
        float Yaw(int i) => phase[i] * 36f + Time.time * 40f;

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < tongues.Count; i++)
            {
                if (tongues[i] == null) continue;
                float p = phase[i];
                float s = 0.75f + 0.25f * Mathf.PerlinNoise(t * 3.5f + p, p) + 0.12f * Mathf.Sin(t * 13f + p * 3f);
                float w = 1f + 0.12f * Mathf.Sin(t * 9f + p);
                tongues[i].localScale = new Vector3(w * grow, s * grow, w * grow);
                float sway = (Mathf.PerlinNoise(p, t * 1.8f) - 0.5f) * 18f;
                tongues[i].localRotation = Quaternion.Euler(0f, Yaw(i), 0f) * Quaternion.Euler(sway, 0f, sway * 0.6f);
            }
        }
    }

    /// Se hunde en el suelo al final de su vida y se destruye.
    public class SinkAway : MonoBehaviour
    {
        float until, depth, sinkTime = 1f;
        Vector3 start;
        public void Init(float life, float d) { until = Time.time + life; depth = d; start = transform.position; }
        void Update()
        {
            float k = (Time.time - until) / sinkTime;
            if (k < 0f) return;
            transform.position = start + Vector3.down * depth * k;
            if (k >= 1f) Destroy(gameObject);
        }
    }

    /// Efecto temporal: deja de emitir partículas tras 'emitFor', apaga la luz y se destruye al acabar.
    public class FadeOutFX : MonoBehaviour
    {
        float stopAt, end, lightStart;
        List<Material> owned; Light lightRef;
        bool stopped;
        public void Init(float emitFor, float tail, List<Material> mats, Light l)
        {
            stopAt = Time.time + emitFor; end = stopAt + tail + 1.5f; owned = mats; lightRef = l;
            if (l != null) lightStart = l.intensity;
        }
        void Update()
        {
            if (!stopped && Time.time >= stopAt)
            {
                stopped = true;
                foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (lightRef != null) lightRef.intensity = lightStart * Mathf.Clamp01((end - 1.5f - Time.time) / 1.2f);
            if (Time.time >= end) Destroy(gameObject);
        }
        void OnDestroy() { if (owned != null) foreach (var m in owned) if (m != null) Destroy(m); }
    }
}
