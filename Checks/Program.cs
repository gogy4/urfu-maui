using Finly;

// Arrange
var ledger = new FakeLedger();
var today = DateTime.Today;
var count = 0;

// Act
var saved = ledger.Add("450", false, "Кафе", today, "Кофе");

// Assert
Check(saved && ledger.Balance == 61550 && ledger.Expenses == 18450 && ledger.Remaining == 1550);
Check(ledger.Find("кофе", 1).Single().Amount == -450);
Check(ledger.Find("Такси").Any() == false);
Check(ledger.Find("Кофе", 2).Any() == false);
Check(ledger.SetLimit("25000") && ledger.Remaining == 6550);
Check(ledger.SetLimit("0") == false && ledger.Limit == 25000);
Check(ledger.SetLimit("10000") && ledger.Remaining == -8450);
foreach (var value in new[] { "0", "", "-2", "xyz", "0.001", "1000000001" })
    Check(ledger.Add(value, false, "Кафе", today, "") == false);
Check(ledger.Add("1", false, "Кафе", today.AddDays(1), "") == false);
Check(ledger.Find().Count() == 4);
Check(ledger.Add("99,50", true, "Прочее", today, "") && ledger.Income == 80099.50m);
Check(ledger.Add("10.50", false, "Кафе", today.AddMonths(-1), "") && ledger.Expenses == 18450 && ledger.Balance == 61639);
Console.WriteLine($"Успешных проверок: {count}");

void Check(bool valid)
{
    if (valid == false) throw new InvalidOperationException($"Не прошла проверка №{count + 1}");
    count++;
}
