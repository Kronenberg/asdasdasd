using System.Collections.Generic;
using Axiom.Core;
using UnityEngine;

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
        }

        readonly List<Body> bodies = new List<Body>();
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
            var paths = UIKit.CreateRect("Paths", root).At(Vector2.zero, Vector2.zero);
            backLayer = UIKit.CreateRect("Back", root).At(Vector2.zero, Vector2.zero);
            var sun = SolarBoard.AddSunVisual(root, Vector2.zero, 190f);
            Tween.ScaleFromTo(sun, 0f, 1f, 0.8f, 0.1f);
            frontLayer = UIKit.CreateRect("Front", root).At(Vector2.zero, Vector2.zero);

            var planets = SolarSystemData.Planets;
            for (int i = 0; i < planets.Length; i++)
            {
                float rx = InnerRadius + i * RadiusStep;
                float ry = rx * Tilt;

                var ring = UIKit.CreateImage(paths, "Orbit" + (i + 1), FxArt.ThinRing, new Color(1, 1, 1, 0.18f));
                ring.rectTransform.At(Vector2.zero, new Vector2(rx * 2f, ry * 2f));
                Tween.ScaleFromTo(ring.transform, 0f, 1f, 0.7f, 0.15f + i * 0.06f);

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
                });
            }
            Place(0f);
        }

        void Update() => Place(Time.deltaTime);

        void Place(float dt)
        {
            foreach (var b in bodies)
            {
                b.Angle = (b.Angle + b.Speed * dt) % 360f;
                float a = b.Angle * Mathf.Deg2Rad;
                float depth = Mathf.Sin(a);                     // +1 = far side (top), -1 = near side (bottom)
                b.Rt.anchoredPosition = new Vector2(Mathf.Cos(a) * b.Rx, depth * b.Ry);
                b.Rt.localScale = Vector3.one * (1f - 0.18f * depth);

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
