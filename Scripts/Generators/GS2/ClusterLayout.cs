using System;
using System.Collections.Generic;

namespace GalacticScale.Generators
{
    internal static class ClusterLayout
    {
        internal static void Apply(GSStars stars, int seed, int shape, int diameter, double gap, bool core)
        {
            var hosts = new List<GSStar>();
            var clearance = 0d;
            var model = MultiStar.Systems.Read(GSSettings.Instance);
            var groups = new HashSet<MultiStar.Group>();
            for (int i = 0; i < stars.Count; i++)
            {
                var star = stars[i];
                var group = model?.Find(i);
                if (group != null)
                {
                    if (!groups.Add(group)) continue;
                    group.Fit();
                    group.Compact(GS2.Random.Mix(GSSettings.Seed, group.Ids[0], 99173));
                    hosts.Add(stars[group.Ids[0]]);
                    clearance = Math.Max(clearance, (group.Motion.Extent + 2.25) / 60d);
                    continue;
                }
                if (star.Decorative)
                {
                    // A native binary companion is relative to its primary.
                    if (star.Name != "Sagittarius A*")
                        clearance = Math.Max(clearance, star.position.magnitude + star.RadiusLY);
                    continue;
                }
                hosts.Add(star);
                clearance = Math.Max(clearance, Math.Max(star.RadiusLY, star.SystemRadius / 60d));
            }

            var arms = shape == 5 ? -1 : shape == 1 ? 0 : (shape - 1) * 2;
            var points = Generate(seed, hosts.Count, arms, diameter, Math.Max(gap, 2 * clearance + .05), core);
            for (var i = 0; i < hosts.Count; i++) hosts[i].position = points[i];
        }

        internal static VectorLF3[] Generate(int seed, int count, int arms, int diameter, double gap, bool core)
        {
            var points = new VectorLF3[count];
            var radius = Math.Max(diameter > 0 ? diameter * 0.5 : 1.7 * Math.Sqrt(count), gap * Math.Sqrt(count) * 0.55);
            var gapSquared = gap * gap;
            // Keep the generator's random stream independent of placement attempts.
            var rng = new System.Random(seed);
            for (var i = 0; i < count; i++)
            {
                var arm = arms == 0 ? 0 : i % arms;
                var total = arms == 0 ? count : (count + arms - 1 - arm) / arms;
                for (var attempt = 0; ; attempt++)
                {
                    var r = Math.Sqrt(rng.NextDouble());
                    var angle = rng.NextDouble() * 2 * Math.PI;
                    if (arms > 0)
                    {
                        var jitter = (rng.NextDouble() - 0.5) * Math.Min(1 + attempt * 0.45, total * 0.5);
                        var u = Math.Max(0.002, Math.Min(0.998, (i / arms + 0.5 + jitter) / total));
                        r = 0.08 + 0.90 * Math.Pow(u, 0.79);
                        var bend = arms == 2 ? 4.7 : arms == 4 ? 3.5 : 2.7;
                        angle = arm * 2 * Math.PI / arms + bend * Math.Pow(r, 0.76)
                            + (rng.NextDouble() + rng.NextDouble() - 1) * (0.18 + 0.035 / r);
                    }

                    VectorLF3 candidate;
                    if (arms == -1)
                    {
                        double u = rng.NextDouble() * 2 - 1;
                        double sphereRadius = Math.Pow(rng.NextDouble(), 1.0 / 3);
                        double equatorial = Math.Sqrt(Math.Max(0, 1 - u * u));
                        candidate = new VectorLF3(radius * sphereRadius * equatorial * Math.Cos(angle),
                            radius * sphereRadius * u, radius * sphereRadius * equatorial * Math.Sin(angle));
                    }
                    else
                    {
                        var height = (rng.NextDouble() + rng.NextDouble() - 1) * (0.09 - 0.05 * r);
                        candidate = new VectorLF3(radius * r * Math.Cos(angle), radius * height, radius * r * Math.Sin(angle));
                    }
                    if (Clear(points, i, candidate, gapSquared, core))
                    {
                        points[i] = candidate;
                        break;
                    }

                    // Restart with more space if an arm is too crowded. Bound retries
                    // even for pathological seeds by falling back to a centred grid.
                    if (attempt < 95) continue;
                    if (radius > 8 * gap * Math.Sqrt(count))
                        return Grid(count, gap);
                    radius *= 1.25;
                    i = -1;
                    break;
                }
            }
            return points;
        }

        private static bool Clear(VectorLF3[] points, int count, VectorLF3 candidate, double gapSquared, bool core)
        {
            if (candidate.sqrMagnitude < (core ? gapSquared : 1e-10)) return false;
            for (var j = 0; j < count; j++)
                if ((candidate - points[j]).sqrMagnitude < gapSquared) return false;
            return true;
        }

        private static VectorLF3[] Grid(int count, double gap)
        {
            var points = new VectorLF3[count];
            var side = 2 * (int)Math.Ceiling(Math.Sqrt(count + 1) / 2);
            var n = 0;
            for (var i = 0; n < count; i++)
            {
                var x = i % side - side / 2;
                var z = i / side - side / 2;
                if (x != 0 || z != 0) points[n++] = new VectorLF3(x * gap, 0, z * gap);
            }
            return points;
        }
    }
}
