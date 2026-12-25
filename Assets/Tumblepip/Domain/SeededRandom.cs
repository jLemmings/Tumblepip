namespace Tumblepip.Domain
{
    /// <summary>
    /// Small xorshift generator. Its state can be saved, so a snapshot resumes
    /// with exactly the same future on every platform.
    /// </summary>
    public sealed class SeededRandom
    {
        public SeededRandom(uint seed) => State = seed == 0 ? 1 : seed;

        public uint State { get; private set; }

        public int Next(int max)
        {
            var x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x;
            return (int)(x % (uint)max);
        }
    }
}
