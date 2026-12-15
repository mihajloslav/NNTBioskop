using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace LoadTest;

public sealed record FilmRepertoar(int Id, string Naziv);

public sealed record FilmDetalji(
    int Id,
    string Naziv,
    string? Opis,
    int TrajanjeMin,
    int GodinaIzdanja,
    int StarosnaGranica,
    bool NaRepertoaru,
    List<string> Zanrovi);

public sealed record ZanrStavka(int Id, string Naziv);

public sealed record UpdateFilmBody(
    string Naziv,
    string? Opis,
    int TrajanjeMin,
    int GodinaIzdanja,
    int StarosnaGranica,
    bool NaRepertoaru,
    List<int> ZanrIds);

public sealed record Brojac(long Repertoar);

public sealed record Odgovor(HttpStatusCode Status, double TrajanjeMs);

public sealed class ApiClient
{
    private readonly HttpClient http;

    public ApiClient(HttpClient http)
    {
        this.http = http;
    }

    public async Task<Odgovor> GetRepertoarAsync(CancellationToken ct)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            using var response = await http.GetAsync("api/filmovi/na-repertoaru", HttpCompletionOption.ResponseContentRead, ct);
            await response.Content.ReadAsByteArrayAsync(ct);
            return new Odgovor(response.StatusCode, System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            return new Odgovor(0, System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }

    public async Task<List<FilmRepertoar>> GetRepertoarListaAsync(CancellationToken ct)
    {
        return await http.GetFromJsonAsync<List<FilmRepertoar>>("api/filmovi/na-repertoaru", ct) ?? [];
    }

    public Task<FilmDetalji?> GetFilmAsync(int id, CancellationToken ct)
    {
        return http.GetFromJsonAsync<FilmDetalji>($"api/filmovi/{id}", ct);
    }

    public async Task<List<ZanrStavka>> GetZanroviAsync(CancellationToken ct)
    {
        return await http.GetFromJsonAsync<List<ZanrStavka>>("api/zanrovi", ct) ?? [];
    }

    public async Task<long> GetBrojacAsync(CancellationToken ct)
    {
        var brojac = await http.GetFromJsonAsync<Brojac>("api/dijagnostika/db-hits", ct);
        return brojac!.Repertoar;
    }

    public async Task ResetBrojacAsync(CancellationToken ct)
    {
        using var response = await http.PostAsync("api/dijagnostika/reset", null, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<string> LoginAsync(string korisnik, string lozinka, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new { userName = korisnik, password = lozinka }, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Login nije uspeo (HTTP {(int)response.StatusCode}).");
        }

        var telo = await response.Content.ReadFromJsonAsync<TokenOdgovor>(ct);
        return telo!.Token;
    }

    public async Task<HttpStatusCode> UpdateFilmAsync(int id, UpdateFilmBody telo, string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/filmovi/{id}")
        {
            Content = JsonContent.Create(telo)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, ct);
        return response.StatusCode;
    }

    private sealed record TokenOdgovor(string Token);
}
