using System.Globalization;

namespace Finly;

public sealed class OperationDetailsPage : FinancePage
{
    public OperationDetailsPage(Operation item)
    {
        Header("Детали операции");
        var income = item.Amount > 0;
        var amount = (income ? "+" : "") + Money(item.Amount);
        Body.Add(Card(new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                Caption(income ? "Доход" : "Расход", 18, Mint),
                Caption(amount, 34, Colors.White)
            }
        }, Ink));

        AddField("Категория", item.Category);
        AddField("Дата", item.Date.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU")));
        AddField("Комментарий", string.IsNullOrWhiteSpace(item.Note) ? "Без комментария" : item.Note);
        Body.Add(ActionButton("Вернуться", async (_, _) => await Navigation.PopAsync()));
    }

    private void AddField(string title, string value)
    {
        Body.Add(new VerticalStackLayout
        {
            Spacing = 4,
            Children = { Caption(title, 15), Caption(value, 21) }
        });
    }
}
