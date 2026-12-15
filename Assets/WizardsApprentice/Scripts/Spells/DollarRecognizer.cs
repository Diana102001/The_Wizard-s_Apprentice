// $1 Unistroke Recognizer (Wobbrock, Wilson & Li, UIST 2007), adapted for 3D wand gestures.
// Pure C#, no Unity components. Templates are generated in code (see GestureTemplates),
// so nothing has to be recorded before the first test.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WizardsApprentice.Spells
{
    public class DollarRecognizer
    {
        public struct Result
        {
            public string Name;
            public float Score; // 0..1, higher is better
            public Result(string name, float score) { Name = name; Score = score; }
        }

        const int NumPoints = 64;
        const float SquareSize = 250f;
        static readonly float HalfDiagonal = 0.5f * Mathf.Sqrt(2f * SquareSize * SquareSize);
        static readonly float Phi = 0.5f * (-1f + Mathf.Sqrt(5f));
        static readonly float AngleRange = 45f * Mathf.Deg2Rad;
        static readonly float AnglePrecision = 2f * Mathf.Deg2Rad;

        readonly List<KeyValuePair<string, List<Vector2>>> _templates = new List<KeyValuePair<string, List<Vector2>>>();

        public void AddTemplate(string name, List<Vector2> rawPoints)
        {
            _templates.Add(new KeyValuePair<string, List<Vector2>>(name, Normalize(rawPoints)));
        }

        public int TemplateCount => _templates.Count;

        public Result Recognize(List<Vector2> rawPoints)
        {
            if (rawPoints == null || rawPoints.Count < 5 || _templates.Count == 0)
                return new Result(null, 0f);

            var pts = Normalize(rawPoints);
            string bestName = null;
            float bestDist = float.MaxValue;
            foreach (var t in _templates)
            {
                float d = DistanceAtBestAngle(pts, t.Value);
                if (d < bestDist) { bestDist = d; bestName = t.Key; }
            }
            return new Result(bestName, 1f - bestDist / HalfDiagonal);
        }

        // ---------- normalisation ----------
        static List<Vector2> Normalize(List<Vector2> raw)
        {
            var p = Resample(raw, NumPoints);
            p = RotateBy(p, -IndicativeAngle(p));
            p = ScaleToSquare(p, SquareSize);
            return TranslateToOrigin(p);
        }

        static float PathLength(List<Vector2> p)
        {
            float d = 0f;
            for (int i = 1; i < p.Count; i++) d += Vector2.Distance(p[i - 1], p[i]);
            return d;
        }

        static List<Vector2> Resample(List<Vector2> raw, int n)
        {
            var pts = new List<Vector2>(raw);
            float interval = PathLength(pts) / (n - 1);
            float D = 0f;
            var outPts = new List<Vector2> { pts[0] };
            for (int i = 1; i < pts.Count; i++)
            {
                float d = Vector2.Distance(pts[i - 1], pts[i]);
                if (d > 0f && D + d >= interval)
                {
                    float t = (interval - D) / d;
                    Vector2 q = pts[i - 1] + t * (pts[i] - pts[i - 1]);
                    outPts.Add(q);
                    pts.Insert(i, q);
                    D = 0f;
                }
                else D += d;
            }
            while (outPts.Count < n) outPts.Add(pts[pts.Count - 1]);
            if (outPts.Count > n) outPts.RemoveRange(n, outPts.Count - n);
            return outPts;
        }

        static Vector2 Centroid(List<Vector2> p)
        {
            Vector2 c = Vector2.zero;
            foreach (var v in p) c += v;
            return c / p.Count;
        }

        static float IndicativeAngle(List<Vector2> p)
        {
            Vector2 c = Centroid(p);
            return Mathf.Atan2(c.y - p[0].y, c.x - p[0].x);
        }

        static List<Vector2> RotateBy(List<Vector2> p, float angle)
        {
            Vector2 c = Centroid(p);
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            var o = new List<Vector2>(p.Count);
            foreach (var v in p)
            {
                float dx = v.x - c.x, dy = v.y - c.y;
                o.Add(new Vector2(dx * cos - dy * sin + c.x, dx * sin + dy * cos + c.y));
            }
            return o;
        }

        static List<Vector2> ScaleToSquare(List<Vector2> p, float size)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (var v in p)
            {
                minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
                minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y);
            }
            float w = Mathf.Max(maxX - minX, 1e-6f), h = Mathf.Max(maxY - minY, 1e-6f);
            // very thin gestures: scale uniformly so they are not blown up into noise
            if (Mathf.Min(w, h) / Mathf.Max(w, h) < 0.3f) { w = h = Mathf.Max(w, h); }
            var o = new List<Vector2>(p.Count);
            foreach (var v in p) o.Add(new Vector2(v.x * size / w, v.y * size / h));
            return o;
        }

        static List<Vector2> TranslateToOrigin(List<Vector2> p)
        {
            Vector2 c = Centroid(p);
            var o = new List<Vector2>(p.Count);
            foreach (var v in p) o.Add(v - c);
            return o;
        }

        // ---------- matching ----------
        static float PathDistance(List<Vector2> a, List<Vector2> b)
        {
            float d = 0f;
            int n = Math.Min(a.Count, b.Count);
            for (int i = 0; i < n; i++) d += Vector2.Distance(a[i], b[i]);
            return d / n;
        }

        static float DistanceAtAngle(List<Vector2> p, List<Vector2> t, float angle)
        {
            return PathDistance(RotateBy(p, angle), t);
        }

        static float DistanceAtBestAngle(List<Vector2> p, List<Vector2> t)
        {
            float a = -AngleRange, b = AngleRange;
            float x1 = Phi * a + (1f - Phi) * b, f1 = DistanceAtAngle(p, t, x1);
            float x2 = (1f - Phi) * a + Phi * b, f2 = DistanceAtAngle(p, t, x2);
            while (Mathf.Abs(b - a) > AnglePrecision)
            {
                if (f1 < f2) { b = x2; x2 = x1; f2 = f1; x1 = Phi * a + (1f - Phi) * b; f1 = DistanceAtAngle(p, t, x1); }
                else { a = x1; x1 = x2; f1 = f2; x2 = (1f - Phi) * a + Phi * b; f2 = DistanceAtAngle(p, t, x2); }
            }
            return Mathf.Min(f1, f2);
        }
    }
}
