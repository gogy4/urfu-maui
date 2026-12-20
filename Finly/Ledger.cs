using System.Globalization;

namespace Finly;

public record Operation(decimal Amount, string Category, DateTime Date, string Note);

public class FakeLedger
{
    private readonly List<Operation> operations =
    [
        new(-12000, "Продукты", DateTime.Today, "Продукты"),
        new(-6000, "Транспорт", DateTime.Today, "Транспорт"),
        new(80000, "Зарплата", DateTime.Today, "Зарплата")
    ];

    public decimal Limit { get; private set; } = 20000;
    public IEnumerable<Operation> Month => operations.Where(x => x.Date.Year == DateTime.Today.Year && x.Date.Month == DateTime.Today.Month);
    public decimal Income => Month.Sum(x => Math.Max(x.Amount, 0));
    public decimal Expenses => Income - Month.Sum(x => x.Amount);
    public decimal Balance => operations.Sum(x => x.Amount);
    public decimal Remaining => Limit - Expenses;

    public IEnumerable<Operation> Find(string query = "", int filter = 0) =>
        operations.Where(x => (filter == 0 || (filter == 1 ? x.Amount < 0 : x.Amount > 0))
            && (x.Note + " " + x.Category).Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.Date);

    private static bool Parse(string input, out decimal amount) =>
        decimal.TryParse(input.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out amount) && amount is > 0 and <= 1000000000 && decimal.Round(amount, 2) == amount;

    public bool SetLimit(string input)
    {
        if (Parse(input, out var value) == false) return false;
        Limit = value;
        return true;
    }

    public bool Add(string input, bool income, string category, DateTime date, string note)
    {
        if (Parse(input, out var value) == false || date.Date > DateTime.Today) return false;
        operations.Insert(0, new(income ? value : -value, category, date.Date, note.Trim()));
        return true;
    }
}
