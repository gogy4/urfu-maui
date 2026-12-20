namespace TravelMatch;

public partial class MainPage : ContentPage
{
    public MainPage() => InitializeComponent();

    private async void ShowResult(object? sender, EventArgs e)
    {
        var name = _Person_.Text?.Trim();
        var email = _Email_.Text?.Trim();
        _Result_.IsVisible = true;
        if (string.IsNullOrWhiteSpace(name) || System.Net.Mail.MailAddress.TryCreate(email, out var parsed) == false || parsed.Address != email)
        {
            _Result_.Text = "Введите имя и корректный адрес электронной почты.";
        }
        else
        {
            var type = _Hike_.IsChecked ? _Hike_ : _Tour_.IsChecked ? _Tour_ : _Rest_;
            var region = _Region_.SelectedItem ?? "на усмотрение организатора";
            var note = _Extra_.IsToggled ? _Note_.Text?.Trim() : "нет";
            _Result_.Text = $"{name} · {email}\nНаправление: {region}\nФормат: {type.Value}\n" +
                $"Начало: {_Date_.Date:dd.MM.yyyy}, дней: {_Days_.Value}\n" +
                $"Питание: {Answer(_Meal_.IsChecked)}, трансфер: {Answer(_Transfer_.IsChecked)}\n" +
                $"Пожелания: {Answer(_Extra_.IsToggled)}. {note}";
        }
        await _Scroll_.ScrollToAsync(_Result_, ScrollToPosition.End, true);
    }

    private static string Answer(bool value) => value ? "да" : "нет";

    private async void ClearForm(object? sender, EventArgs e)
    {
        _Person_.Text = _Email_.Text = _Note_.Text = _Result_.Text = string.Empty;
        _Region_.SelectedIndex = -1;
        _Hike_.IsChecked = true;
        _Meal_.IsChecked = _Transfer_.IsChecked = _Extra_.IsToggled = _Result_.IsVisible = false;
        _Days_.Value = 7;
        _Date_.Date = new DateTime(2027, 6, 15);
        await _Scroll_.ScrollToAsync(0, 0, true);
    }
}
