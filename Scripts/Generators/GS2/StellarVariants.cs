using System;

namespace GalacticScale.Generators
{
    internal static class StellarVariants
    {
        // Preserve the host spectral class and native type for saves, themes and assets.
        // Rates apply to eligible primary stars, with an independent, seed-local roll.
        internal static void Apply(GSStar star, GSGenPreferences preferences)
        {
            var dwarf = star.Type == EStarType.MainSeqStar && star.Spectr == ESpectrType.M;
            var blue = star.Spectr == ESpectrType.B || star.Spectr == ESpectrType.O;
            var red = star.Spectr == ESpectrType.M || star.Spectr == ESpectrType.K;
            if (!dwarf && (star.Type != EStarType.GiantStar || !(red || blue))) return;
            var rate = preferences.GetInt(dwarf ? "brownDwarfRate" : "supergiantRate", 0);
            if (rate <= 0) return;
            var random = new System.Random(GS2.Random.Mix(GSSettings.Seed, star.Seed, 0x766172));
            if (random.Next(100) >= rate) return;
            if (dwarf)
            {
                star.StellarVariant = "Brown dwarf";
                star.temperature = random.Next(1200, 2501);
                star.mass = random.Next(20, 75) / 1000f;
                star.radius = Math.Min(0.18f, star.radius * 0.5f);
                star.luminosity = Math.Max(0.01f, Math.Min(0.08f, star.luminosity * 0.25f));
                return;
            }

            var hyper = random.Next(100) < preferences.GetInt("hypergiantShare", 20);
            star.StellarVariant = blue
                ? (hyper ? "Blue hypergiant" : "Blue supergiant")
                : (hyper ? "Red hypergiant" : "Red supergiant");
            var rank = random.Next(1, 4);
            var radius = hyper ? 48 + 5 * rank : 26 + 4 * rank;
            star.radius = Math.Max(star.radius, blue ? radius * 0.65f : radius);
            star.mass = Math.Max(star.mass, (hyper ? 14 : 8) + rank * 3);
            star.temperature = blue ? 17000 + rank * 3000 : 3200 + rank * 100;
            star.luminosity = Math.Max(star.luminosity, (hyper ? 18 : 10) + 4 * rank);
        }
    }
}
