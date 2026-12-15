namespace Application.Common
{
    public enum CacheMode
    {
        None,
        Memory,
        MemoryInvalidate,
        Hybrid
    }

    public class CacheOptions
    {
        public CacheMode Mode { get; set; } = CacheMode.None;
    }
}
