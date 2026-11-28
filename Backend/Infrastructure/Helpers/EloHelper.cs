namespace Infrastructure.Helpers;

// ELO-рейтинг и ранги киберспортсменов
public static class EloHelper
{
    public const int StartRating = 1000;
    public const int KFactor = 32;
    public const string Overall = "overall"; // общий рейтинг по всем играм

    // Ожидаемый результат игрока A против B (от 0 до 1)
    public static double ExpectedScore(int ratingA, int ratingB) =>
        1.0 / (1.0 + Math.Pow(10, (ratingB - ratingA) / 400.0));

    // Новые рейтинги после матча. scoreA: 1 — победа A, 0 — поражение, 0.5 — ничья
    public static (int NewA, int NewB) Calculate(int ratingA, int ratingB, double scoreA)
    {
        var delta = (int)Math.Round(KFactor * (scoreA - ExpectedScore(ratingA, ratingB)));
        // изменение симметрично — сумма рейтингов сохраняется
        return (ratingA + delta, ratingB - delta);
    }

    public static string GetRank(int rating) => rating switch
    {
        < 1100 => "Bronze",
        < 1300 => "Silver",
        < 1500 => "Gold",
        < 1700 => "Platinum",
        _ => "Diamond"
    };

    // KDA = (убийства + ассисты) / смерти; при 0 смертей делим на 1
    public static double Kda(int kills, int deaths, int assists) =>
        Math.Round((kills + assists) / (double)Math.Max(1, deaths), 2);
}
