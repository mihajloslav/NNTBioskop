namespace Application.Common
{
    public enum CacheMode
    {
        None,
        Memory
    }

    public class CacheOptions
    {
        public CacheMode Mode { get; set; } = CacheMode.None;
    }
}
