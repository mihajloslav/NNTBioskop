namespace Application.Filmovi
{
    public record ProjekcijaDto(int Id, string Sala, DateTime Pocetak, decimal CenaKarte);

    public record FilmRepertoarDto(
        int Id,
        string Naziv,
        string? Opis,
        int TrajanjeMin,
        int GodinaIzdanja,
        int StarosnaGranica,
        List<string> Zanrovi,
        List<string> GlavniGlumci,
        List<ProjekcijaDto> Projekcije);

    public record UlogaDto(int GlumacId, string Glumac, string NazivLika, bool GlavnaUloga);

    public record FilmDetaljiDto(
        int Id,
        string Naziv,
        string? Opis,
        int TrajanjeMin,
        int GodinaIzdanja,
        int StarosnaGranica,
        bool NaRepertoaru,
        DateTime DatumIzmene,
        List<string> Zanrovi,
        List<UlogaDto> Uloge);
}
