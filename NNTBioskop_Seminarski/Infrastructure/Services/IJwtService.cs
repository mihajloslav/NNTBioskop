namespace Infrastructure.Services
{
    public interface IJwtService
    {
        string GenerateToken(string id, string userName, IEnumerable<string> roles);
    }
}
