using System.Collections.Generic;
using Axiom.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// A tilted, living solar system: planets travel along elliptical orbits around the Sun.
    /// Inner planets move faster (like in real life). Planets on the far side pass behind the Sun
    /// and look slightly smaller, which gives a 3D feeling.
    /// </summary>
    public class OrbitSystem : MonoBehaviour
    {
        const float Tilt = 0.36f;           // ellipse height / width
        const float InnerRadius = 150f;
        const float RadiusStep = 42f;
        const float BaseSpeed = 40f;        // degrees per second for the innermost orbit

        sealed class Body
        {
            public RectTransform Rt;
            public float Rx, Ry, Speed, Angle;
            public bool InFront;
            public Image[] Trail;
        }

        sealed class Rock
        {
            public RectTransform Rt;
            public float R, Angle, Speed;
        }

        const int TrailDots = 12;
        const float BeltRadius = InnerRadius + 3.5f * RadiusStep; // between Mars and Jupiter

        readonly List<Body> bodies = new List<Body>();
        readonly List<Rock> belt = new List<Rock>();
        RectTransform paths;
        float age; // tails fade in after the planets have popped in
        RectTransform backLayer, frontLayer;

        public static OrbitSystem Create(RectTransform parent, Vector2 center)
        {
            var root = UIKit.CreateRect("OrbitSystem", parent).At(center, Vector2.zero);
            var system = root.gameObject.AddComponent<OrbitSystem>();
            system.Build(root);
            return system;
        }

        void Build(RectTransform root)
        {
            paths = UIKit.CreateRect("Paths", root).At(Vector2.zero, Vector2.zero);
            backLayer = UIKit.CreateRect("Back", root).At(Vector2.zero, Vector2.zero);
            var sun = SolarBoard.AddSunVisual(root, Vector2.zero, 190f);
            Tween.ScaleFromTo(sun, 0f, 1f, 0.8f, 0.1f);
            frontLayer = UIKit.CreateRect("Front", root).At(Vector2.zero, Vector2.zero);

            var planets = SolarSystemData.Planets;
            for (int i = 0; i < planets.Length; i++)
            {
                float rx = InnerRadius + i * RadiusStep;
                float ry = rx * Tilt;

                // dotted pixel orbit tinted with the planet's colour
                var tint = Color.Lerp(planets[i].Base, Color.white, 0.45f);
                var ring = UIKit.CreateImage(paths, "Orbit" + (i + 1), DottedOrbit(rx, ry, i), tint);
                ring.raycastTarget = false;
                ring.rectTransform.At(Vector2.zero, new Vector2(rx * 2f, ry * 2f));
                Tween.ScaleFromTo(ring.transform, 0f, 1f, 0.7f, 0.15f + i * 0.06f);

                // glowing tail behind the planet
                var trail = new Image[TrailDots];
                for (int k = 0; k < TrailDots; k++)
                {
                    trail[k] = UIKit.CreateImage(paths, "Trail", null, tint);
                    trail[k].raycastTarget = false;
                }

                var view = SolarBoard.AddPlanet(frontLayer, planets[i], Vector2.zero, 0.42f);
                Tween.ScaleFromTo(view.Visual.transform, 0f, 1f, 0.5f, 0.35f + i * 0.07f);

                bodies.Add(new Body
                {
                    Rt = view.Root,
                    Rx = rx,
                    Ry = ry,
                    // Kepler-like: angular speed falls with distance^1.5
                    Speed = BaseSpeed * Mathf.Pow(InnerRadius / rx, 1.5f),
                    Angle = Random.Range(0f, 360f),
                    InFront = true,
                    Trail = trail,
                });
            }
            BuildBelt();
            Place(0f);
        }

        void Update() => Place(Time.deltaTime);

        /// <summary>Asteroid belt: little grey pixel rocks circling between Mars and Jupiter.</summary>
        void BuildBelt()
        {
            var shades = new[] { new Color(0.62f, 0.58f, 0.66f), new Color(0.75f, 0.7f, 0.74f), new Color(0.52f, 0.48f, 0.58f) };
            for (int i = 0; i < 70; i++)
            {
                var img = UIKit.CreateImage(paths, "Rock", null, shades[i % shades.Length]);
                img.raycastTarget = false;
                float sz = Random.Range(3f, 7f);
                img.rectTransform.sizeDelta = new Vector2(sz, sz);
                float r = BeltRadius + Random.Range(-9f, 9f);
                belt.Add(new Rock
                {
                    Rt = img.rectTransform,
                    R = r,
                    Angle = Random.Range(0f, 360f),
                    Speed = BaseSpeed * Mathf.Pow(InnerRadius / r, 1.5f) * Random.Range(0.85f, 1.1f),
                });
                Tween.ScaleFromTo(img.transform, 0f, 1f, 0.5f, 0.5f + Random.Range(0f, 0.6f));
            }
        }

        /// <summary>
        /// An orbit drawn as chunky pixel dashes on a small texture (scaled up with point filtering).
        /// The far half (top) is fainter than the near half, which makes the system look tilted in 3D.
        /// </summary>
        static Sprite DottedOrbit(float rx, float ry, int index)
        {
            const float pixel = 3f; // screen pixels per texel
            int w = Mathf.CeilToInt(rx * 2f / pixel) + 2, h = Mathf.CeilToInt(ry * 2f / pixel) + 2;
            var px = new Color[w * h];
            float ex = (w - 2) * 0.5f, ey = (h - 2) * 0.5f;
            float cx = w * 0.5f, cy = h * 0.5f;
            float circumference = 2f * Mathf.PI * Mathf.Sqrt((ex * ex + ey * ey) * 0.5f);
            int samples = Mathf.CeilToInt(circumference * 3f);
            float dash = 3f, gap = 2.5f, offset = index * 1.7f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float along = t * circumference + offset;
                if (along % (dash + gap) >= dash) continue;
                float a = t * Mathf.PI * 2f;
                int x = Mathf.Clamp(Mathf.FloorToInt(cx + Mathf.Cos(a) * ex), 0, w - 1);
                int y = Mathf.Clamp(Mathf.FloorToInt(cy + Mathf.Sin(a) * ey), 0, h - 1);
                float depth = Mathf.Sin(a); // +1 far (top), -1 near (bottom)
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 0.18f, (depth + 1f) * 0.5f));
            }
            return PixelArt.ToSprite(px, w, h);
        }

        void Place(float dt)
        {
            age += dt;
            float appear = Mathf.Clamp01((age - 0.9f) / 0.6f);
            foreach (var r in belt)
            {
                r.Angle = (r.Angle + r.Speed * dt) % 360f;
                float ra = r.Angle * Mathf.Deg2Rad;
                r.Rt.anchoredPosition = new Vector2(Mathf.Cos(ra) * r.R, Mathf.Sin(ra) * r.R * Tilt);
            }

            foreach (var b in bodies)
            {
                b.Angle = (b.Angle + b.Speed * dt) % 360f;
                float a = b.Angle * Mathf.Deg2Rad;
                float depth = Mathf.Sin(a);                     // +1 = far side (top), -1 = near side (bottom)
                b.Rt.anchoredPosition = new Vector2(Mathf.Cos(a) * b.Rx, depth * b.Ry);
                b.Rt.localScale = Vector3.one * (1f - 0.18f * depth);

                // tail: dots trailing behind along the orbit, fading and shrinking
                float step = 13f / b.Rx; // about 13 px apart
                for (int k = 0; k < b.Trail.Length; k++)
                {
                    float ta = a - (k + 1) * step;
                    float td = Mathf.Sin(ta);
                    float f = 1f - (k + 1f) / (b.Trail.Length + 1f);
                    var dot = b.Trail[k];
                    dot.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ta) * b.Rx, td * b.Ry);
                    float sz = (3f + 6f * f) * (1f - 0.18f * td);
                    dot.rectTransform.sizeDelta = new Vector2(sz, sz);
                    var c = dot.color;
                    c.a = 0.75f * f * f * appear;
                    dot.color = c;
                }

                bool front = depth < 0f;
                if (front != b.InFront)
                {
                    b.InFront = front;
                    b.Rt.SetParent(front ? frontLayer : backLayer, false);
                }
            }
        }
    }
}
