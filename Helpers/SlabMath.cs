namespace MongoLib.Helpers
{
    /// <summary>Slab = 1 minute counted from the Unix epoch. Writer and reader must use the same values.</summary>
    internal static class SlabMath
    {
        public const long SlabLengthMicros = 60_000_000L;

        public static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Timestamp expected in UTC. One tick is 100 ns, so 10 ticks is 1 µs.</summary>
        public static long MicrosSinceEpoch(DateTime timestamp)
        {
            return (timestamp.Ticks - Epoch.Ticks) / 10;
        }

        public static DateTime FromMicrosSinceEpoch(long micros)
        {
            return Epoch.AddTicks(micros * 10);
        }

        public static int SlabOf(long micros)
        {
            return (int)(micros / SlabLengthMicros);
        }

        public static long SlabStartMicros(int slab)
        {
            return slab * SlabLengthMicros;
        }
    }
}