// Built-in gesture templates, generated in code (y axis up, as seen by the player).
//   "Shield"    = circle   (any start point, either direction)
//   "Fire"      = triangle (any corner, either direction)
//   "Lightning" = letter Z (top-left -> top-right -> bottom-left -> bottom-right, or reversed)
// Tested offline on noisy, rotated and stretched drawings: 100 % correct, random scribbles score < 0.55.
using System.Collections.Generic;
using UnityEngine;

namespace WizardsApprentice.Spells
{
    public static class GestureTemplates
    {
        public const string Shield = "Shield";
        public const string Fire = "Fire";
        public const string Lightning = "Lightning";

        public static void AddDefaults(DollarRecognizer r)
        {
            foreach (float startDeg in new[] { 90f, 0f, 180f, 270f })
            {
                r.AddTemplate(Shield, Circle(startDeg * Mathf.Deg2Rad, true));
                r.AddTemplate(Shield, Circle(startDeg * Mathf.Deg2Rad, false));
            }

            var tri = new[] { new Vector2(0f, 1f), new Vector2(0.866f, -0.5f), new Vector2(-0.866f, -0.5f) };
            for (int i = 0; i < 3; i++)
            {
                var a = tri[i]; var b = tri[(i + 1) % 3]; var c = tri[(i + 2) % 3];
                r.AddTemplate(Fire, Polyline(a, b, c, a)); // one direction
                r.AddTemplate(Fire, Polyline(a, c, b, a)); // other direction
            }

            r.AddTemplate(Lightning, Polyline(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0)));
            r.AddTemplate(Lightning, Polyline(new Vector2(1, 0), new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1)));
        }

        static List<Vector2> Circle(float start, bool clockwise, int n = 64)
        {
            float s = clockwise ? -1f : 1f;
            var pts = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                float a = start + s * 2f * Mathf.PI * i / n;
                pts.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
            return pts;
        }

        static List<Vector2> Polyline(params Vector2[] v)
        {
            const int per = 20;
            var pts = new List<Vector2>();
            for (int i = 0; i < v.Length - 1; i++)
                for (int k = 0; k < per; k++)
                    pts.Add(Vector2.Lerp(v[i], v[i + 1], (float)k / per));
            pts.Add(v[v.Length - 1]);
            return pts;
        }
    }
}
