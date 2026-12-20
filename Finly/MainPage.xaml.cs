using System.Globalization;
using Microsoft.Maui.Controls.Shapes;

namespace Finly;

public class FinanceViewModel(FakeLedger ledger)
{
    public FakeLedger Ledger { get; } = ledger;
    public string Balance => Money(Ledger.Balance);
    public string Income => Money(Ledger.Income);
    public string Expenses => Money(Ledger.Expenses);
    public string BudgetTitle => Ledger.Remaining < 0 ? "Перерасход" : "Осталось до лимита";
    public string Remaining => Money(Math.Abs(Ledger.Remaining));
    public static string Money(decimal value) => value.ToString("N" + (value % 1 == 0 ? "0" : "2"), CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
}

public class FinancePage : ContentPage
{
    protected static readonly Color Ink = Color.FromArgb("#172D27");
    protected static readonly Color Mint = Color.FromArgb("#CEFA91");
    protected static readonly FinanceViewModel Model = new(new FakeLedger());
    protected FakeLedger Ledger => Model.Ledger;
    protected readonly VerticalStackLayout Body = new() { Padding = new Thickness(20, 32), Spacing = 16, MaximumWidthRequest = 620 };
    protected static string Money(decimal value) => FinanceViewModel.Money(value);

    public FinancePage()
    {
        BackgroundColor = Color.FromArgb("#F3F6F1");
        BindingContext = Model;
        Content = new ScrollView { Content = Body };
    }

    protected static Label Caption(string text, int size = 16, Color? color = null) =>
        new() { Text = text, FontSize = size, TextColor = color ?? Ink, FontAttributes = size >= 19 ? FontAttributes.Bold : FontAttributes.None };

    protected void Header(string title)
    {
        Body.Clear();
        Body.Add(Caption("FINLY     /     " + DateTime.Today.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU")).ToUpperInvariant(), 14));
        Body.Add(Caption(title, 32));
    }

    protected static Border Card(View view, Color? color = null) => new()
    {
        Content = view, BackgroundColor = color ?? Colors.White, Padding = 16,
        StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 18 }
    };

    protected static Button ActionButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, TextColor = Ink, BackgroundColor = Mint, HeightRequest = 54, CornerRadius = 18 };
        button.Clicked += handler;
        return button;
    }

    protected View Row(Operation item)
    {
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 6 };
        var title = string.IsNullOrEmpty(item.Note) ? item.Category : item.Note;
        grid.Add(Caption($"{title}\n{item.Date:dd.MM} · {item.Category}", 15));
        grid.Add(Caption((item.Amount > 0 ? "+" : "") + Money(item.Amount)), 1);
        var card = Card(grid);
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (Navigation.NavigationStack.LastOrDefault() is OperationDetailsPage) return;
            await Navigation.PushAsync(new OperationDetailsPage(item));
        };
        card.GestureRecognizers.Add(tap);
        SemanticProperties.SetHint(card, "Открыть детали операции");
        return card;
    }
}

public partial class MainPage : FinancePage
{
    public MainPage() => InitializeComponent();

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Header("Обзор");
        var amount = Caption("", 38, Colors.White);
        amount.SetBinding(Label.TextProperty, nameof(FinanceViewModel.Balance));
        Body.Add(Card(new VerticalStackLayout
        {
            Spacing = 9,
            Children = { Caption("Баланс", 16, Mint), amount, Caption("Доходы     " + Model.Income, 16, Colors.White), Caption("Расходы    " + Model.Expenses, 16, Colors.White) }
        }, Ink));
        Body.Add(ActionButton("Добавить операцию   ＋", async (_, _) => await Navigation.PushAsync(new OperationPage())));
        Body.Add(Caption("Последние операции", 20));
        foreach (var item in Ledger.Find().Take(3)) Body.Add(Row(item));
    }
}

public class OperationPage : FinancePage
{
    public OperationPage()
    {
        Header("Операция");
        var kind = new Picker { ItemsSource = new[] { "Расход", "Доход" }, SelectedIndex = 0 };
        var amount = new Entry { Placeholder = "Сумма в рублях", Keyboard = Keyboard.Numeric };
        var category = new Picker { ItemsSource = new[] { "Кафе", "Продукты", "Транспорт", "Зарплата", "Прочее" }, SelectedIndex = 0 };
        kind.SelectedIndexChanged += (_, _) => category.SelectedIndex = kind.SelectedIndex == 1 ? 4 : 0;
        var date = new DatePicker { MaximumDate = DateTime.Today, Date = DateTime.Today, Format = "dd.MM.yyyy" };
        var note = new Entry { Placeholder = "Комментарий", MaxLength = 90 };
        var error = Caption("", 15, Colors.DarkRed);
        foreach (var field in new View[] { kind, amount, category, date, note }) Body.Add(Card(field));
        Body.Add(error);
        Body.Add(ActionButton("Сохранить", async (sender, _) =>
        {
            if (Ledger.Add(amount.Text ?? "", kind.SelectedIndex == 1, (string)category.SelectedItem, date.Date ?? DateTime.Today, note.Text ?? "") == false)
            {
                error.Text = "Введите сумму больше нуля до 1 млрд ₽ с точностью до копейки.";
                return;
            }
            ((Button)sender!).IsEnabled = false;
            await Navigation.PopAsync();
        }));
        Body.Add(ActionButton("Назад", async (_, _) => await Navigation.PopAsync()));
    }
}

public class HistoryPage : FinancePage
{
    private readonly Entry query = new() { Placeholder = "Поиск по комментарию или категории" };
    private readonly Picker filter = new() { ItemsSource = new[] { "Все операции", "Расходы", "Доходы" }, SelectedIndex = 0 };
    private readonly VerticalStackLayout list = new() { Spacing = 10 };

    public HistoryPage()
    {
        Header("История");
        Body.Add(query);
        Body.Add(filter);
        Body.Add(ActionButton("Сбросить поиск", (_, _) => { query.Text = ""; filter.SelectedIndex = 0; }));
        Body.Add(list);
        query.TextChanged += (_, _) => Refresh();
        filter.SelectedIndexChanged += (_, _) => Refresh();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    private void Refresh()
    {
        list.Clear();
        foreach (var item in Ledger.Find(query.Text ?? "", filter.SelectedIndex)) list.Add(Row(item));
        if (list.Count == 0) list.Add(Caption("Ничего не найдено", 20));
    }
}

public class AnalyticsPage : FinancePage
{
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Header("Аналитика");
        Body.Add(Caption("Потрачено за месяц"));
        Body.Add(Caption(Model.Expenses, 36));
        foreach (var group in Ledger.Month.Where(x => x.Amount < 0).GroupBy(x => x.Category).OrderBy(g => g.Sum(x => x.Amount)))
        {
            var total = -group.Sum(x => x.Amount);
            Body.Add(Caption(group.Key + "     " + Money(total), 19));
            Body.Add(new ProgressBar { Progress = (double)(total / Ledger.Expenses), ProgressColor = Ink, HeightRequest = 12 });
        }
        Body.Add(ActionButton("Проверить бюджет", (_, _) => Shell.Current.CurrentItem.CurrentItem = Shell.Current.CurrentItem.Items[3]));
    }
}

public class BudgetPage : FinancePage
{
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Render();
    }

    private void Render()
    {
        Header("Бюджет");
        Body.Add(Caption(Model.BudgetTitle));
        Body.Add(Caption(Model.Remaining, 36));
        Body.Add(new ProgressBar { Progress = Math.Min(1, (double)(Ledger.Expenses / Ledger.Limit)), ProgressColor = Ink });
        Body.Add(Card(Caption("Расходы     " + Model.Expenses)));
        Body.Add(Card(Caption("Лимит     " + Money(Ledger.Limit))));
        var input = new Entry { Placeholder = "Новый лимит в рублях", Keyboard = Keyboard.Numeric, IsVisible = false };
        var error = Caption("", 15, Colors.DarkRed);
        Body.Add(input);
        Body.Add(error);
        Body.Add(ActionButton("Изменить лимит", (sender, _) =>
        {
            if (input.IsVisible == false)
            {
                input.IsVisible = true;
                ((Button)sender!).Text = "Сохранить лимит";
                input.Focus();
                return;
            }
            if (Ledger.SetLimit(input.Text ?? "") == false)
            {
                error.Text = "Введите положительный лимит до 1 млрд ₽ с точностью до копейки.";
                return;
            }
            Render();
        }));
    }
}
