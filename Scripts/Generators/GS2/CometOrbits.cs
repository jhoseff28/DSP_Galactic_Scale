using System;

namespace GalacticScale.Generators
{
    internal static class CometOrbits
    {
        internal static void Assign(GSStar star, GSPlanet comet, int profile, float minimumOrbit, float spacing)
        {
            var rng = new System.Random(GS2.Random.Mix(GSSettings.Seed, star.Seed, 0x636f6d));
            var clearance = comet.RadiusAU + Math.Max(0.03, spacing);
            var floor = Math.Max(star.RadiusAU, minimumOrbit) + clearance;
            var inner = double.PositiveInfinity;
            foreach (var planet in star.Planets)
                inner = Math.Min(inner, planet.OrbitRadius * (1 - planet.OrbitEccentricity) - planet.SystemRadius);

            var edge = Math.Max(floor, star.OutermostOrbitRadius + clearance);
            var (axis, eccentricity) = Create(rng, profile, floor, inner, edge);
            comet.OrbitRadius = (float)axis;
            comet.OrbitEccentricity = (float)eccentricity;
            comet.OrbitArgumentOfPeriapsis = (float)(360 * rng.NextDouble());
        }

        internal static (double axis, double eccentricity) Create(System.Random rng, int profile,
            double floor, double inner, double edge)
        {
            // Mixed, exterior, inner crossing and long period follow the dropdown order.
            if (profile == 1)
            {
                var pick = rng.NextDouble();
                profile = pick < 0.3 ? 2 : pick < 0.7 ? 3 : 4;
            }

            if (profile != 2 && inner > floor && !double.IsInfinity(inner))
            {
                var q = floor + (inner - floor) * (0.12 + 0.55 * rng.NextDouble());
                var target = profile == 3 ? inner + 0.08 : edge + 0.48;
                var e = profile == 3 ? 0.30 + 0.35 * rng.NextDouble() : 0.70 + 0.25 * rng.NextDouble();
                var ratio = (1 + e) / (1 - e);
                q = Math.Max(q, target / ratio);
                var far = Math.Min(q * ratio, edge * 3 + 1);
                // Keep periapsis inside the first orbit or use the exterior fallback.
                if (q < inner && far > inner)
                    return ((q + far) * 0.5, (far - q) / (far + q));
            }

            var exterior = 0.04 + 0.16 * rng.NextDouble();
            return ((edge + 0.48) / (1 - exterior), exterior);
        }
    }
}
