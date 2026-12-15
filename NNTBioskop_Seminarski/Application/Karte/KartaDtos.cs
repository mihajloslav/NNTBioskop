namespace Application.Karte
{
    public record KartaDto(
        int Id,
        string Film,
        string Sala,
        int Red,
        int Broj,
        DateTime Pocetak,
        decimal Cena,
        DateTime DatumKupovine);
}
