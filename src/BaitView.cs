using System.Collections.Generic;
using UnityEngine;

namespace MonsterBait
{
    /// <summary>
    /// What everyone sees and hears: the four shows animated in code on the robot's nodes, the eye glow,
    /// disco spots, siren lights, confetti/sparks, and the music. Local only, driven by the host's state.
    /// </summary>
    internal sealed class BaitView
    {
        readonly BaitItem bait;
        readonly BaitRig rig;
        readonly Material[] eyeMats;
        readonly AudioSource music, shot;
        readonly Light glow, spotL, spotR, sirenA, sirenB;
        readonly Bits bits;
        readonly Vector3 rootPos;
        readonly Quaternion rootRot;

        float animT, stateT, lastPhase, flash, nextBits;
        static Texture2D cookie;

        static float Vol => ModConfig.Volume.Value;

        internal BaitView(BaitItem bait, Transform visual)
        {
            this.bait = bait;
            rig = BaitModel.Rig(visual);
            rootPos = visual.localPosition;
            rootRot = visual.localRotation;
            eyeMats = new Material[rig.EyeRenderers.Length];
            for (int i = 0; i < eyeMats.Length; i++) eyeMats[i] = rig.EyeRenderers[i].material;

            var sources = bait.GetComponents<AudioSource>(); // the last two are ours, see BaitPrefab.AddSounds
            music = Audio(sources[sources.Length - 2], 2f, 30f);
            music.loop = true;
            shot = Audio(sources[sources.Length - 1], 2f, 30f);

            glow = MakeLight(rig.Head, LightType.Point, new Vector3(0, .069f, .11f), new Color(1f, .5f, .15f), .8f, 1.2f);
            spotL = MakeLight(rig.Head, LightType.Spot, BaitModel.EyeL + new Vector3(0, 0, .005f), Color.magenta, 6f, 14f);
            spotR = MakeLight(rig.Head, LightType.Spot, BaitModel.EyeR + new Vector3(0, 0, .005f), Color.cyan, 6f, 14f);
            foreach (var s in new[] { spotL, spotR }) { s.spotAngle = 95f; s.cookie = Cookie; }
            sirenA = MakeLight(rig.Root, LightType.Point, new Vector3(-.1f, .15f, 0), new Color(1f, .1f, .08f), 2.5f, 4f);
            sirenB = MakeLight(rig.Root, LightType.Point, new Vector3(.1f, .15f, 0), new Color(.15f, .3f, 1f), 2.5f, 4f);
            bits = new Bits();
            Rest();
        }

        internal void Dispose() => bits.Dispose();

        internal void Changed(BaitState from, BaitState to)
        {
            stateT = 0;
            if (to == BaitState.Winding)
            {
                shot.pitch = 1; shot.PlayOneShot(Sfx.Ratchet, .8f * Vol);
            }
            if (to == BaitState.Show)
            {
                if (from != BaitState.Show) animT = 0;
                music.clip = bait.Show switch
                {
                    ShowKind.Disco => Sfx.Disco,
                    ShowKind.Fanfare => Sfx.Fanfare,
                    ShowKind.Breakdance => Sfx.Breaks,
                    _ => null,
                };
                music.pitch = 1;
                if (music.clip) { music.volume = .85f * Vol; music.Play(); }
                if (bait.Show == ShowKind.Fanfare) bits.Burst(rig.Head.position + Vector3.up * .1f, 26, Bits.Confetti, 2.2f);
            }
            if (to != BaitState.Show) music.Stop();
            if (to == BaitState.Done) { shot.pitch = 1; shot.PlayOneShot(Sfx.Sproing, .9f * Vol); }
            if (to == BaitState.Idle) Rest();
        }

        internal void Tick(float dt)
        {
            stateT += dt;
            bits.Tick(dt);
            if (bait.Equipped) { Lights(false, false, false); return; }
            switch (bait.State)
            {
                case BaitState.Idle:
                    Lights(false, false, false);
                    Eyes(new Color(1f, .45f, .1f) * .15f);
                    return;
                case BaitState.Winding:
                    Rest();
                    rig.Key.localRotation = Quaternion.AngleAxis(-stateT * 900f, Vector3.forward);
                    rig.Body.localPosition = new Vector3(Mathf.Sin(stateT * 90f) * .002f, 0, 0);
                    bool blink = (int)(stateT * 8) % 2 == 0;
                    Eyes(blink ? new Color(1f, .5f, .1f) * 2f : Color.black);
                    Lights(blink, false, false);
                    return;
                case BaitState.Done:
                    Lights(false, false, false);
                    Eyes(Color.black);
                    float fall = Mathf.SmoothStep(0, 1, stateT / .35f);
                    rig.Root.localRotation = rootRot * Quaternion.Euler(-88f * fall, 0, 0);
                    rig.Root.localPosition = rootPos + new Vector3(0, .02f * fall, 0);
                    if (stateT > .7f && stateT - dt <= .7f) { shot.pitch = 1; shot.PlayOneShot(Sfx.Pop, 1f * Vol); bits.Burst(rig.Body.position + Vector3.up * .1f, 18, Bits.Sparks, 1.8f); }
                    return;
            }

            // Show: slows down like a spring running out over the last WindDown seconds.
            float tempo = Mathf.Clamp(bait.Remaining / 1.6f, .3f, 1f);
            animT += dt * tempo;
            music.pitch = Mathf.Lerp(.55f, 1f, Mathf.InverseLerp(.3f, 1f, tempo));
            rig.Key.localRotation = Quaternion.AngleAxis(animT * 120f, Vector3.forward);
            flash = Mathf.Max(0, flash - dt * 6f);
            Rest(keepKey: true);
            switch (bait.Show)
            {
                case ShowKind.Cymbals: Cymbals(); break;
                case ShowKind.Disco: Disco(); break;
                case ShowKind.Fanfare: Fanfare(); break;
                case ShowKind.Breakdance: Breakdance(dt); break;
            }
        }

        // ------------------------------------------------------------------ shows

        void Cymbals()
        {
            const float rate = 2.4f;
            float p = animT * rate % 1f;
            float c = p < .5f ? Mathf.SmoothStep(0, 1, p / .5f) : 1f - Mathf.SmoothStep(0, 1, (p - .5f) / .5f);
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(stateT * 4f));
            float close = Mathf.Lerp(-.25f, 1f, c * c);
            Clap(rig.ArmL, rig.CymbalL, -1, lift, close);
            Clap(rig.ArmR, rig.CymbalR, +1, lift, close);
            if (lastPhase < .5f && p >= .5f)
            {
                shot.pitch = Random.Range(.94f, 1.08f);
                shot.PlayOneShot(Sfx.Cymbal, .85f * Vol);
                flash = 1;
            }
            lastPhase = p;
            float bob = Mathf.Abs(Mathf.Sin(animT * rate * Mathf.PI));
            rig.Body.localPosition = new Vector3(0, bob * .012f, 0);
            rig.Head.localRotation = Quaternion.Euler(-10f * c, 14f * Mathf.Sin(animT * 1.7f), 5f * Mathf.Sin(animT * rate * Mathf.PI * 2));
            Eyes(Color.Lerp(new Color(1f, .5f, .1f) * 1.5f, Color.white * 4f, flash));
            Show(cymbals: true);
            Lights(true, false, false);
            glow.intensity = .8f + flash * 2.5f;
        }

        void Disco()
        {
            const float bps = 2f; // 120 BPM
            float beat = animT * bps;
            float b = beat % 1f;
            float hit = Mathf.Exp(-b * 6f);
            rig.Body.localRotation = Quaternion.Euler(0, 18f * Mathf.Sin(animT * Mathf.PI), 6f * Mathf.Sin(beat * Mathf.PI));
            rig.Body.localPosition = new Vector3(0, hit * .01f, 0);
            rig.Head.localRotation = Quaternion.Euler(-12f * hit, 0, 8f * Mathf.Sin(beat * Mathf.PI));
            bool up = ((int)(beat / 2)) % 2 == 0;
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((beat % 2f) * 3f));
            // Right arm points up to the sky, then down across the hips; left hand on the hip.
            float raise = up ? Mathf.Lerp(-5f, 140f, k) : Mathf.Lerp(140f, -5f, k);
            Arm(rig.ArmR, -1, up ? 25f : 35f, up ? 0f : 25f * k, raise);
            Arm(rig.ArmL, +1, -15f, 0f, 35f + 5f * hit);
            float hue = animT * .25f % 1f;
            var a = Color.HSVToRGB(hue, .85f, 1f);
            var c2 = Color.HSVToRGB((hue + .5f) % 1f, .85f, 1f);
            spotL.color = a; spotR.color = c2;
            spotL.transform.localRotation = Quaternion.Euler(-15f + 20f * Mathf.Sin(animT * .9f), -25f + 30f * Mathf.Sin(animT * .6f), animT * 70f);
            spotR.transform.localRotation = Quaternion.Euler(-15f + 20f * Mathf.Sin(animT * .8f + 1f), 25f + 30f * Mathf.Sin(animT * .7f + 2f), -animT * 70f);
            spotL.intensity = spotR.intensity = 4.5f + 2.5f * hit;
            Eyes(Color.Lerp(a, c2, .5f) * (2.5f + 2f * hit));
            Lights(false, true, false);
            Show();
        }

        void Fanfare()
        {
            // The tune is 6 s: two phrases with a rest after each.
            float t = animT % 6f;
            bool blowing = (t < 2.47f) || (t > 2.92f && t < 5.25f);
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(stateT * 3f));
            TrumpetUp(lift);
            float wave = Mathf.Sin(animT * 9f);
            Arm(rig.ArmL, +1, blowing ? 10f : 40f, 0f, blowing ? 25f : 120f + 25f * wave);
            float lean = blowing ? Mathf.Clamp01((t % 2.9f) / 2.4f) : 0f;
            rig.Body.localRotation = Quaternion.Euler(-9f * lean, 0, 0);
            rig.Head.localRotation = Quaternion.Euler(-12f * lean, 0, blowing ? 0 : 8f * wave);
            Eyes(new Color(1f, .78f, .25f) * (blowing ? 2.5f : 1.2f));
            Show(trumpet: true);
            Lights(true, false, false);
            glow.color = new Color(1f, .75f, .3f);
            float phrase = t < 2.9f ? t / 2.47f : (t - 2.92f) / 2.33f;
            if (lastPhase < 1f && phrase >= 1f) bits.Burst(rig.Head.position + Vector3.up * .12f, 24, Bits.Confetti, 2f);
            lastPhase = phrase;
        }

        void Breakdance(float dt)
        {
            // Flip onto its head, then spin. The visual root sits at the top of the item box when upside down.
            float flip = Mathf.SmoothStep(0, 1, Mathf.Clamp01(stateT / .5f));
            float spin = animT * 600f + Mathf.Sin(animT * 2f) * 40f;
            var upside = Quaternion.Euler(0, spin * flip, 0) * Quaternion.Euler(180f * flip, 0, 0);
            rig.Root.localRotation = rootRot * upside;
            rig.Root.localPosition = Vector3.Lerp(rootPos, -rootPos, flip) + new Vector3(0, .01f * Mathf.Abs(Mathf.Sin(animT * 8f)) * flip, 0);
            float wind = Mathf.Sin(animT * 6f);
            Arm(rig.ArmL, +1, 10f * wind, 0f, 85f + 15f * wind);
            Arm(rig.ArmR, -1, -10f * wind, 0f, 85f - 15f * wind);
            bool red = (int)(animT * 4f) % 2 == 0;
            sirenA.intensity = red ? 3f : 0f;
            sirenB.intensity = red ? 0f : 3f;
            Eyes(red ? new Color(1f, .15f, .1f) * 3f : new Color(.2f, .35f, 1f) * 3f);
            Lights(false, false, true);
            Show();
            if (flip >= 1f && Time.time >= nextBits)
            {
                nextBits = Time.time + .12f;
                bits.Burst(rig.Head.position, 3, Bits.Sparks, 1.4f);
            }
        }

        // ------------------------------------------------------------------ helpers

        // From Astra's MODEL.md: lift 58.67 deg forward, then swing in; the plates touch at 36.64 deg.
        const float ClapLift = 58.671307f, ClapClose = 36.642391f;

        /// <summary>Raise both arms, swing them in; the cymbal counter-rotates so the plates stay parallel. s: -1 left, +1 right.</summary>
        static void Clap(Transform arm, Transform cymbal, float s, float lift, float close)
        {
            if (!arm) return;
            var raise = Quaternion.AngleAxis(-ClapLift * lift, Vector3.right);
            arm.localRotation = Quaternion.AngleAxis(-s * ClapClose * close, Vector3.up) * raise;
            if (cymbal) cymbal.localRotation = Quaternion.Inverse(arm.localRotation) * raise;
        }

        /// <summary>Right hand brings the trumpet to the visor (MODEL.md "Fanfare"): turn about the grip.</summary>
        void TrumpetUp(float lift)
        {
            rig.ArmR.localRotation = Quaternion.AngleAxis(-44f * lift, Vector3.up) * Quaternion.AngleAxis(-74f * lift, Vector3.right);
            if (!rig.Trumpet) return;
            var wrist = Quaternion.Inverse(rig.ArmR.localRotation) * Quaternion.AngleAxis(-14f * lift, Vector3.right);
            rig.Trumpet.localRotation = wrist;
            rig.Trumpet.localPosition = BaitModel.TrumpetGrip + wrist * (BaitModel.TrumpetPivot - BaitModel.TrumpetGrip);
        }

        /// <summary>
        /// Poses an arm that hangs straight down at rest. forward lifts it to the front, inward swings it
        /// toward the body's centre line once lifted, side raises it out to the side. sign: +1 left, -1 right.
        /// </summary>
        static void Arm(Transform arm, float sign, float forward, float inward, float side)
        {
            if (!arm) return;
            arm.localRotation = Quaternion.Euler(-forward, sign * inward, -sign * side);
        }

        void Rest(bool keepKey = false)
        {
            rig.Root.localPosition = rootPos;
            rig.Root.localRotation = rootRot;
            rig.Body.localPosition = Vector3.zero;
            rig.Body.localRotation = Quaternion.identity;
            rig.Head.localRotation = Quaternion.identity;
            rig.ArmL.localRotation = Quaternion.identity;
            rig.ArmR.localRotation = Quaternion.identity;
            if (rig.CymbalL) rig.CymbalL.localRotation = Quaternion.identity;
            if (rig.CymbalR) rig.CymbalR.localRotation = Quaternion.identity;
            if (rig.Trumpet) { rig.Trumpet.localRotation = Quaternion.identity; rig.Trumpet.localPosition = BaitModel.TrumpetPivot; }
            if (!keepKey) rig.Key.localRotation = Quaternion.identity;
            Show();
            glow.color = new Color(1f, .5f, .15f);
        }

        void Show(bool cymbals = false, bool trumpet = false)
        {
            if (rig.CymbalL) rig.CymbalL.gameObject.SetActive(cymbals);
            if (rig.CymbalR) rig.CymbalR.gameObject.SetActive(cymbals);
            if (rig.Trumpet) rig.Trumpet.gameObject.SetActive(trumpet);
        }

        void Eyes(Color c)
        {
            foreach (var m in eyeMats)
            {
                if (!m) continue;
                m.SetColor("_EmissionColor", c);
            }
        }

        void Lights(bool g, bool disco, bool siren)
        {
            glow.enabled = g;
            spotL.enabled = spotR.enabled = disco;
            sirenA.enabled = sirenB.enabled = siren;
        }

        static AudioSource Audio(AudioSource a, float min, float max)
        {
            a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = min; a.maxDistance = max;
            a.playOnAwake = false; a.dopplerLevel = 0;
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) a.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup;
            return a;
        }

        static Light MakeLight(Transform parent, LightType type, Vector3 at, Color c, float intensity, float range)
        {
            var go = new GameObject("BaitLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light>();
            l.type = type; l.color = c; l.intensity = intensity; l.range = range;
            l.shadows = LightShadows.None;
            l.enabled = false;
            return l;
        }

        /// <summary>Spotlight cookie: a grid of soft dots, so the eyes throw disco-ball spots on the walls.</summary>
        static Texture2D Cookie
        {
            get
            {
                if (cookie) return cookie;
                const int size = 128, cells = 9;
                cookie = new Texture2D(size, size, TextureFormat.Alpha8, false) { name = "MonsterBait.DiscoCookie", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color[size * size];
                var rnd = new System.Random(7);
                float cell = (float)size / cells;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = (x + .5f) / cell, cy = (y + .5f) / cell;
                    int ix = (int)cx, iy = (int)cy;
                    // Jitter dot centres a little so the pattern looks like a mirror ball, not a grid.
                    var j = new System.Random(ix * 31 + iy * 17);
                    float ox = .5f + ((float)j.NextDouble() - .5f) * .35f, oy = .5f + ((float)j.NextDouble() - .5f) * .35f;
                    float d = new Vector2(cx - ix - ox, cy - iy - oy).magnitude;
                    float dot = Mathf.Clamp01(1f - Mathf.Max(0, d - .12f) / .06f);
                    float edge = Mathf.Clamp01(1.15f - new Vector2(x - size / 2f, y - size / 2f).magnitude / (size / 2f)) ;
                    px[y * size + x] = new Color(1, 1, 1, dot * Mathf.Clamp01(edge * 2f));
                }
                cookie.SetPixels(px);
                cookie.Apply(false, true);
                return cookie;
            }
        }
    }

    /// <summary>Small pool of quads for confetti and sparks (no particle system assets needed).</summary>
    internal sealed class Bits
    {
        internal const int Confetti = 0, Sparks = 1;
        const int Max = 60;
        sealed class Bit { public Transform T; public Renderer R; public Vector3 V, Spin; public float Life; public int Kind; }
        readonly List<Bit> pool = new List<Bit>();
        GameObject holder;
        static Material[] confettiMats;
        static Material sparkMat;

        static readonly Color[] Colors =
        {
            new Color(1f, .3f, .3f), new Color(1f, .8f, .2f), new Color(.3f, .9f, .4f), new Color(.3f, .6f, 1f), new Color(1f, .4f, .9f), Color.white,
        };

        void Ensure()
        {
            if (holder) return;
            holder = new GameObject("MonsterBait.Bits");
            if (confettiMats == null)
            {
                confettiMats = new Material[Colors.Length];
                for (int i = 0; i < Colors.Length; i++)
                {
                    var m = new Material(BaitModel.Lit) { color = Colors[i], hideFlags = HideFlags.HideAndDontSave };
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Colors[i] * .35f);
                    confettiMats[i] = m;
                }
                sparkMat = new Material(BaitModel.Lit) { color = new Color(1f, .8f, .35f), hideFlags = HideFlags.HideAndDontSave };
                sparkMat.EnableKeyword("_EMISSION");
                sparkMat.SetColor("_EmissionColor", new Color(1f, .7f, .25f) * 4f);
            }
        }

        internal void Burst(Vector3 at, int count, int kind, float speed)
        {
            Ensure();
            for (int i = 0; i < count; i++)
            {
                Bit b = null;
                foreach (var x in pool) if (x.Life <= 0) { b = x; break; }
                if (b == null)
                {
                    if (pool.Count >= Max) return;
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.Destroy(q.GetComponent<Collider>());
                    q.transform.SetParent(holder.transform, false);
                    b = new Bit { T = q.transform, R = q.GetComponent<Renderer>() };
                    b.R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    pool.Add(b);
                }
                b.Kind = kind;
                b.T.gameObject.SetActive(true);
                b.T.position = at;
                b.T.rotation = Random.rotation;
                if (kind == Confetti)
                {
                    b.T.localScale = new Vector3(.025f, .015f, 1f);
                    b.R.sharedMaterial = confettiMats[Random.Range(0, confettiMats.Length)];
                    b.V = new Vector3(Random.Range(-1f, 1f), Random.Range(1.2f, 2f), Random.Range(-1f, 1f)) * speed * .6f;
                    b.Life = Random.Range(1.6f, 2.4f);
                }
                else
                {
                    b.T.localScale = Vector3.one * .012f;
                    b.R.sharedMaterial = sparkMat;
                    var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * .6f + .2f;
                    b.V = dir * speed * Random.Range(.6f, 1.2f);
                    b.Life = Random.Range(.25f, .5f);
                }
                b.Spin = Random.insideUnitSphere * 720f;
            }
        }

        internal void Tick(float dt)
        {
            foreach (var b in pool)
            {
                if (b.Life <= 0) continue;
                b.Life -= dt;
                if (b.Life <= 0) { b.T.gameObject.SetActive(false); continue; }
                if (b.Kind == Confetti)
                {
                    b.V += Vector3.down * 2.2f * dt;
                    b.V *= 1f - 2.2f * dt; // air drag: confetti flutters down
                    b.V.y = Mathf.Max(b.V.y, -.45f);
                }
                else b.V += Vector3.down * 9f * dt;
                b.T.position += b.V * dt;
                b.T.Rotate(b.Spin * dt, Space.Self);
            }
        }

        internal void Dispose()
        {
            if (holder) Object.Destroy(holder);
            pool.Clear();
        }
    }
}
