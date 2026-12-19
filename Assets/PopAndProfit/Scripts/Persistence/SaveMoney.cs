using System.Globalization;

namespace PopAndProfit
{
    internal static class SaveMoney
    {
        internal static string Write(decimal amount) => amount.ToString("G29", CultureInfo.InvariantCulture);
        internal static decimal Read(string amount) => decimal.Parse(amount, NumberStyles.Float, CultureInfo.InvariantCulture);
        internal static bool IsValid(string amount) =>
            decimal.TryParse(amount, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value) && value >= 0m;
    }
}
