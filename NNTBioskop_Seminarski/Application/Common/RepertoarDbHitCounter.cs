namespace Application.Common
{
    public static class RepertoarDbHitCounter
    {
        private static long count;

        public static long Increment() => Interlocked.Increment(ref count);

        public static long Read() => Interlocked.Read(ref count);

        public static void Reset() => Interlocked.Exchange(ref count, 0);
    }
}
