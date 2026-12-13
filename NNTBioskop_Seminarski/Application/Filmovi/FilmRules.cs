using FluentValidation;

namespace Application.Filmovi
{
    public static class FilmRules
    {
        private static readonly int[] DozvoljeneStarosneGranice = [0, 7, 12, 14, 16, 18];

        public static IRuleBuilderOptions<T, string> DNazivFilma<T>(this IRuleBuilder<T, string> rule)
        {
            return rule
                .Must(n => n is not null && n.Trim().Length is >= 1 and <= 200)
                .WithMessage("Naziv filma mora imati izmedju 1 i 200 znakova.");
        }

        public static IRuleBuilderOptions<T, string?> DOpis<T>(this IRuleBuilder<T, string?> rule)
        {
            return rule.MaximumLength(2000).WithMessage("Opis moze imati najvise 2000 znakova.");
        }

        public static IRuleBuilderOptions<T, int> DTrajanje<T>(this IRuleBuilder<T, int> rule)
        {
            return rule.InclusiveBetween(1, 600).WithMessage("Trajanje mora biti izmedju 1 i 600 minuta.");
        }

        public static IRuleBuilderOptions<T, int> DGodina<T>(this IRuleBuilder<T, int> rule)
        {
            return rule
                .Must(g => g >= 1888 && g <= DateTime.Now.Year + 1)
                .WithMessage("Godina izdanja mora biti izmedju 1888 i sledece godine.");
        }

        public static IRuleBuilderOptions<T, int> DStarosnaGranica<T>(this IRuleBuilder<T, int> rule)
        {
            return rule
                .Must(s => DozvoljeneStarosneGranice.Contains(s))
                .WithMessage("Starosna granica mora biti 0, 7, 12, 14, 16 ili 18.");
        }

        public static IRuleBuilderOptions<T, List<int>> BarJedanZanr<T>(this IRuleBuilder<T, List<int>> rule)
        {
            return rule
                .Must(z => z is { Count: > 0 })
                .WithMessage("Film mora imati bar jedan zanr.")
                .Must(z => z is null || z.Distinct().Count() == z.Count)
                .WithMessage("Zanrovi se ne smeju ponavljati.");
        }
    }
}
