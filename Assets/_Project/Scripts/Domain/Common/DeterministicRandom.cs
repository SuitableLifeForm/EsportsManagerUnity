using System;
using System.Collections.Generic;

namespace EsportsManager.Domain.Common
{
    public static class DeterministicRandom
    {
        private const uint FnvOffsetBasis32 = 2166136261;
        private const uint FnvPrime32 = 16777619;
        private const uint Mask31Bits = 0x7fffffff;

        public static int GenerateSeedFromText(string seedText)
        {
            if (seedText == null)
            {
                throw new ArgumentNullException(nameof(seedText));
            }

            ulong hash = FnvOffsetBasis32;

            foreach (char character in seedText)
            {
                hash ^= character;
                hash *= FnvPrime32;
                hash &= Mask31Bits;
            }

            return (int)hash;
        }

        public static int DeriveSeed(int baseSeed, string label)
        {
            int labelSeed = GenerateSeedFromText(label);
            return (baseSeed + labelSeed) & (int)Mask31Bits;
        }

        public sealed class Rng
        {
            // Custom deterministic PRNG for gameplay shuffles.
            // Requirements:
            // - Stable across runtimes (no dependency on System.Random implementation)
            // - UnityEngine-free
            // - Small and easy to reason about
            // This is not intended for security or cryptography.
            private uint state;

            public Rng(int seed)
            {
                uint seed31 = (uint)seed & Mask31Bits;
                // Avoid the all-zero state trap by mixing in a non-zero constant.
                state = seed31 ^ 0xA3C59AC3u;
            }

            public int NextIntInclusive(int min, int max)
            {
                if (max < min)
                {
                    throw new ArgumentOutOfRangeException(nameof(max), "max must be >= min.");
                }

                uint range = (uint)(max - min + 1);
                uint value = NextUIntBounded(range);
                return min + (int)value;
            }

            private uint NextUIntBounded(uint bound)
            {
                if (bound == 0)
                {
                    // Full uint range.
                    return NextUInt();
                }

                uint threshold = (uint)(unchecked((0u - bound)) % bound);
                while (true)
                {
                    uint r = NextUInt();
                    if (r >= threshold)
                    {
                        return r % bound;
                    }
                }
            }

            private uint NextUInt()
            {
                // Simple linear-congruential step in 32-bit space.
                // Constants are arbitrary odd numbers chosen for full-period behavior with 2^32 modulus.
                state = unchecked(state * 1597334677u + 3812015801u);

                // Light output scrambling to reduce visible patterns in low bits.
                uint x = state;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                x *= 3266489917u;
                x ^= x >> 16;
                return x;
            }
        }

        public static void ShuffleInPlace<T>(IList<T> list, Rng rng)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (rng == null)
            {
                throw new ArgumentNullException(nameof(rng));
            }

            if (list.Count <= 1)
            {
                return;
            }

            for (int i = list.Count - 1; i >= 1; i--)
            {
                int j = rng.NextIntInclusive(0, i);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        public static T PickRandomOrDefault<T>(IReadOnlyList<T> list, Rng rng)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (rng == null)
            {
                throw new ArgumentNullException(nameof(rng));
            }

            if (list.Count == 0)
            {
                return default;
            }

            int index = rng.NextIntInclusive(0, list.Count - 1);
            return list[index];
        }
    }
}

