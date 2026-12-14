using System.Globalization;

namespace KawiarniaApp;

internal sealed class DashboardForm : Form
{
    private static readonly Color Ink = Color.FromArgb(25, 39, 61);
    private static readonly Color Night = Color.FromArgb(31, 44, 64);
    private static readonly Color Blue = Color.FromArgb(43, 82, 140);
    private static readonly Color Muted = Color.FromArgb(84, 99, 121);
    private static readonly Color Background = Color.FromArgb(241, 245, 250);
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");
    private readonly ICafeStore store;
    private readonly bool demo;
    private readonly Panel content = new() { Dock = DockStyle.Fill };
    private readonly FlowLayoutPanel navigation = new() { Dock = DockStyle.Left, Width = 195, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new(12, 20, 12, 12), BackColor = Night };
    private CafeSnapshot state = new([], [], [], [], []);
    private int selected = 1;
    private string page = "hall";
    private bool uk;
    private int category;
    private bool connected;

    public DashboardForm(ICafeStore store, bool demo)
    {
        this.store = store;
        this.demo = demo;
        Text = "Kawiarnia";
        Size = new Size(1220, 800);
        MinimumSize = new Size(1140, 710);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        BackColor = Background;
        Controls.Add(content);
        Controls.Add(navigation);
        Shown += (_, _) => Reload();
    }

    private string T(string pl, string ua) => uk ? ua : pl;
    private static string Money(decimal amount) => amount.ToString("N2", Polish) + " zł";
    private CafeOrder? Current => state.Orders.SingleOrDefault(order => order.TableId == selected && !order.Closed);
    private string TableName(int id) => T("Stolik ", "Столик ") + id;

    private void Reload()
    {
        try
        {
            state = store.Read();
            connected = true;
            if (state.Tables.Count > 0 && state.Tables.All(table => table.Id != selected)) selected = state.Tables[0].Id;
        }
        catch (Exception ex)
        {
            connected = false;
            ShowError(ex);
        }
        Render();
    }

    private void ShowError(Exception ex)
    {
        string message = ex.Message switch
        {
            var value when value.Contains("ORDER_LOCKED") => T("Nie można już zmienić tego zamówienia.", "Це замовлення вже не можна змінити."),
            var value when value.Contains("PRODUCT_UNAVAILABLE") => T("Ta pozycja jest niedostępna.", "Ця позиція недоступна."),
            var value when value.Contains("QUANTITY_LIMIT") => T("Maksymalna ilość to 999.", "Максимальна кількість — 999."),
            _ => ex.Message
        };
        MessageBox.Show(this, message, T("Błąd", "Помилка"), MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Change(Action action)
    {
        try { action(); }
        catch (Exception ex) { ShowError(ex); }
        Reload();
    }

    private static void Clear(Control parent)
    {
        while (parent.Controls.Count > 0) parent.Controls[0].Dispose();
    }

    private static Label Label(string value, float size = 10, FontStyle style = FontStyle.Regular, Color? color = null) =>
        new() { Text = value, AutoSize = true, Font = new Font("Segoe UI", size, style), ForeColor = color ?? Ink, Margin = new(0, 0, 0, 5) };

    private static Button Button(string value, Action action, bool primary = false)
    {
        var button = new Button
        {
            Text = value, AutoSize = true, MinimumSize = new Size(32, 34), FlatStyle = FlatStyle.Flat,
            ForeColor = primary ? Color.White : Ink, BackColor = primary ? Blue : Color.FromArgb(229, 236, 247),
            Padding = new(8, 0, 8, 0), Margin = new(0, 0, 7, 7), Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => action();
        return button;
    }

    private static FlowLayoutPanel Flow(int width, bool vertical = true) => new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = width,
        MinimumSize = new Size(width, 0), MaximumSize = new Size(width, 0),
        FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight,
        WrapContents = !vertical, Margin = new(0, 0, 0, 9)
    };

    private static FlowLayoutPanel Card(int width)
    {
        var card = Flow(width);
        card.BackColor = Color.White;
        card.Padding = new(13);
        return card;
    }

    private void Open(string target)
    {
        page = target;
        Render();
    }

    private void Render()
    {
        SuspendLayout();
        Clear(navigation);
        Clear(content);
        Text = T("Kawiarnia · Panel obsługi", "Кав’ярня · Панель обслуговування");
        var brand = Label(T("KAWIARNIA", "КАВ’ЯРНЯ"), 13, FontStyle.Bold, Color.White);
        brand.Margin = new(5, 0, 0, 24);
        navigation.Controls.Add(brand);
        AddNav("hall", T("Sala i stoliki", "Зала і столики"));
        AddNav("active", T("Zamówienia", "Замовлення"));
        AddNav("menu", T("Menu", "Меню"));
        AddNav("bills", T("Rachunki", "Рахунки"));
        AddNav("history", T("Historia", "Історія"));
        var language = Button(uk ? "PL · Polski" : "UA · Українська", () => { uk = !uk; Render(); });
        language.Margin = new(0, 16, 0, 8);
        navigation.Controls.Add(language);
        navigation.Controls.Add(Label(demo ? T("Tryb demonstracyjny", "Демонстраційний режим") : "Microsoft SQL Server", 9, color: Color.WhiteSmoke));

        var screen = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, Padding = new(24, 19, 16, 12), BackColor = Background
        };
        content.Controls.Add(screen);
        if (!connected)
        {
            screen.Controls.Add(Label(T("Nie udało się wczytać danych.", "Не вдалося завантажити дані."), 19, FontStyle.Bold));
            screen.Controls.Add(Button(T("Spróbuj ponownie", "Спробувати ще раз"), Reload, true));
            ResumeLayout();
            return;
        }

        screen.Controls.Add(Label(page switch
        {
            "active" => T("Aktywne zamówienia", "Активні замовлення"),
            "menu" => T("Menu", "Меню"),
            "bills" => T("Rachunki", "Рахунки"),
            "history" => T("Historia zamówień", "Історія замовлень"),
            _ => T("Sala i stoliki", "Зала і столики")
        }, 25, FontStyle.Bold));

        if (page == "history") RenderHistory(screen, false);
        else if (page == "bills") RenderHistory(screen, true);
        else if (page == "active") RenderActive(screen);
        else
        {
            var body = Flow(950, false);
            body.WrapContents = false;
            screen.Controls.Add(body);
            if (page == "menu") RenderMenu(body);
            else RenderHall(body);
            RenderOrder(body);
        }
        ResumeLayout();
    }

    private void AddNav(string target, string label)
    {
        var button = Button(label, () => Open(target), true);
        button.BackColor = page == target ? Blue : Night;
        button.Width = 166;
        button.Height = 40;
        button.AutoSize = false;
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.AccessibleDescription = page == target ? T("Wybrano", "Вибрано") : null;
        navigation.Controls.Add(button);
    }

    private void RenderHall(Control parent)
    {
        var panel = Flow(544);
        parent.Controls.Add(panel);
        var stats = Flow(544, false);
        panel.Controls.Add(stats);
        int occupied = state.Orders.Count(x => !x.Closed);
        decimal sales = state.Orders.Where(x => x.Receipt?.PaidAt?.Date == DateTime.Today).Sum(x => x.Total);
        Stat(stats, T("Wszystkie", "Усі"), state.Tables.Count.ToString());
        Stat(stats, T("Zajęte", "Зайняті"), occupied.ToString());
        Stat(stats, T("Wolne", "Вільні"), (state.Tables.Count - occupied).ToString());
        Stat(stats, T("Sprzedaż dziś", "Продажі за день"), Money(sales));
        foreach (var room in state.Tables.GroupBy(x => x.Room))
        {
            panel.Controls.Add(Label(uk ? room.Key == "Taras" ? "Тераса" : room.Key == "Sala główna" ? "Головна зала" : room.Key : room.Key, 13, FontStyle.Bold));
            var tiles = Flow(544, false);
            panel.Controls.Add(tiles);
            foreach (var table in room)
            {
                var active = state.Orders.SingleOrDefault(order => order.TableId == table.Id && !order.Closed);
                var status = active?.Receipt != null ? T("Do opłacenia", "Очікує оплати") :
                    active != null ? T("W trakcie", "В роботі") : T("Wolny", "Вільний");
                var button = Button($"{TableName(table.Id)}\n{status}", () => { selected = table.Id; Render(); }, selected == table.Id);
                button.AccessibleDescription = $"{T("Liczba miejsc", "Кількість місць")} {table.Seats}";
                button.AutoSize = false;
                button.Size = new(165, 76);
                if (selected != table.Id && active != null) button.BackColor = Color.FromArgb(252, 237, 214);
                tiles.Controls.Add(button);
            }
        }
    }

    private static void Stat(Control parent, string title, string value)
    {
        var card = Card(126);
        card.Margin = new(0, 0, 7, 9);
        card.Controls.Add(Label(title, 8, color: Muted));
        card.Controls.Add(Label(value, 14, FontStyle.Bold));
        parent.Controls.Add(card);
    }

    private void RenderOrder(Control parent)
    {
        var panel = Card(340);
        parent.Controls.Add(panel);
        var order = Current;
        panel.Controls.Add(Label(TableName(selected), 16, FontStyle.Bold));
        panel.Controls.Add(Label(order == null ? T("Brak aktywnego zamówienia", "Немає активного замовлення") :
            T("Zamówienie", "Замовлення") + $" #{order.Id} · {order.OpenedAt:HH:mm}", 9, color: Muted));
        if (order != null)
        {
            foreach (var line in order.Lines)
            {
                var row = Flow(308);
                row.Controls.Add(Label($"{line.Quantity} × {(uk ? line.Ukrainian : line.Polish)}  ·  {Money(line.Total)}"));
                if (order.Receipt == null)
                {
                    var quantity = Flow(308, false);
                    var minus = Button("−", () => Change(() => store.ChangeLine(selected, line.ProductId, -1)));
                    minus.AccessibleName = T("Zmniejsz ilość", "Зменшити кількість");
                    QuantityButton(minus);
                    quantity.Controls.Add(minus);
                    var plus = Button("+", () => Change(() => store.ChangeLine(selected, line.ProductId, 1)));
                    plus.AccessibleName = T("Zwiększ ilość", "Збільшити кількість");
                    plus.Enabled = state.Products.Any(x => x.Id == line.ProductId && x.Active);
                    QuantityButton(plus);
                    quantity.Controls.Add(plus);
                    row.Controls.Add(quantity);
                }
                panel.Controls.Add(row);
            }
        }
        panel.Controls.Add(Label(T("Razem", "Разом") + "  " + Money(order?.Total ?? 0), 16, FontStyle.Bold));
        if (order?.Receipt == null)
        {
            if (page != "menu") panel.Controls.Add(Button(T("Dodaj z menu", "Додати з меню"), () => Open("menu"), true));
            if (order != null) panel.Controls.Add(Button(T("Wystaw rachunek", "Створити рахунок"), () => Issue(order)));
        }
        else
        {
            panel.Controls.Add(Label(T("Rachunek", "Рахунок") + $" #{order.Receipt.Id}", 11, FontStyle.Bold));
            foreach (var method in state.Methods)
                panel.Controls.Add(Button(T("Opłać · ", "Оплатити · ") + T(method.Polish, method.Ukrainian), () => Pay(order, method), true));
        }
    }

    private static void QuantityButton(Button button)
    {
        button.AutoSize = false;
        button.MinimumSize = new Size(34, 28);
        button.Size = button.MinimumSize;
        button.Padding = Padding.Empty;
    }

    private void Issue(CafeOrder order) => Change(() => store.Issue(order.Id));

    private void Pay(CafeOrder order, PaymentMethod method)
    {
        if (MessageBox.Show(this, T("Zarejestrować płatność?", "Зареєструвати оплату?") + "  " + Money(order.Total),
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            Change(() => store.Pay(order.Id, method.Id));
    }

    private void RenderMenu(Control parent)
    {
        var panel = Flow(544);
        parent.Controls.Add(panel);
        var tools = Flow(544, false);
        tools.Controls.Add(Button(T("Wszystkie", "Усі"), () => { category = 0; Render(); }, category == 0));
        foreach (var group in state.Categories)
            tools.Controls.Add(Button(T(group.Polish, group.Ukrainian), () => { category = group.Id; Render(); }, category == group.Id));
        tools.Controls.Add(Button(T("Nowa pozycja", "Нова позиція"), () => Edit(null), true));
        panel.Controls.Add(tools);
        foreach (var item in state.Products.Where(x => category == 0 || x.CategoryId == category))
        {
            var card = Card(526);
            card.Controls.Add(Label($"{item.Symbol}  {item.Name(uk)}   ·   {Money(item.Price)}", 12, FontStyle.Bold));
            var actions = Flow(480, false);
            var add = Button(T("Dodaj do zamówienia", "Додати в замовлення"), () => Change(() => store.ChangeLine(selected, item.Id, 1)), true);
            add.Enabled = item.Active && Current?.Receipt == null;
            actions.Controls.Add(add);
            actions.Controls.Add(Button(T("Edytuj", "Редагувати"), () => Edit(item)));
            actions.Controls.Add(Button(T("Usuń", "Видалити"), () => Delete(item)));
            if (!item.Active) actions.Controls.Add(Label(T("Niedostępna", "Недоступна"), color: Muted));
            card.Controls.Add(actions);
            panel.Controls.Add(card);
        }
    }

    private void Edit(MenuProduct? item)
    {
        using var dialog = new Form
        {
            Text = item == null ? T("Nowa pozycja", "Нова позиція") : T("Edycja menu", "Редагування меню"),
            Size = new(420, 400), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false, MaximizeBox = false, Font = Font
        };
        var form = Flow(390);
        form.Padding = new(19);
        dialog.Controls.Add(form);
        var pl = new TextBox { Width = 330, MaxLength = 100, Text = item?.Polish ?? "" };
        var ua = new TextBox { Width = 330, MaxLength = 100, Text = item?.Ukrainian ?? "" };
        var groups = new ComboBox { Width = 330, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var group in state.Categories) groups.Items.Add(T(group.Polish, group.Ukrainian));
        groups.SelectedIndex = item == null ? 0 : state.Categories.ToList().FindIndex(group => group.Id == item.CategoryId);
        var price = new NumericUpDown { Width = 130, DecimalPlaces = 2, Minimum = 0.01m, Maximum = 10000, Value = item?.Price ?? 1 };
        var active = new CheckBox { Text = T("Dostępna", "Доступна"), Checked = item?.Active ?? true, AutoSize = true };
        form.Controls.AddRange([Label(T("Nazwa po polsku", "Польська назва")), pl, Label(T("Nazwa po ukraińsku", "Українська назва")), ua,
            Label(T("Kategoria", "Категорія")), groups, Label(T("Cena (zł)", "Ціна (zł)")), price, active]);
        var save = Button(T("Zapisz", "Зберегти"), () =>
        {
            if (string.IsNullOrWhiteSpace(pl.Text) || string.IsNullOrWhiteSpace(ua.Text) || groups.SelectedIndex < 0)
            {
                MessageBox.Show(dialog, T("Uzupełnij obie nazwy i wybierz kategorię.", "Вкажи обидві назви й вибери категорію."));
                return;
            }
            try
            {
                store.SaveProduct(new(item?.Id ?? 0, state.Categories[groups.SelectedIndex].Id, pl.Text.Trim(), ua.Text.Trim(), price.Value, active.Checked));
                dialog.DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { ShowError(ex); }
        }, true);
        form.Controls.Add(save);
        dialog.AcceptButton = save;
        if (dialog.ShowDialog(this) == DialogResult.OK) Reload();
    }

    private void Delete(MenuProduct item)
    {
        if (MessageBox.Show(this, T("Usunąć pozycję z menu?", "Видалити позицію з меню?"),
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Change(() =>
        {
            if (!store.DeleteProduct(item.Id))
                MessageBox.Show(this, T("Pozycja istnieje w zamówieniach. Została oznaczona jako niedostępna.",
                    "Позиція є в замовленнях. Її позначено як недоступну."));
        });
    }

    private void RenderActive(Control parent)
    {
        var orders = state.Orders.Where(x => !x.Closed).ToList();
        if (orders.Count == 0) parent.Controls.Add(Label(T("Brak aktywnych zamówień.", "Немає активних замовлень."), color: Muted));
        foreach (var order in orders)
            parent.Controls.Add(Button($"{TableName(order.TableId)}   ·   #{order.Id}   ·   {Money(order.Total)}",
                () => { selected = order.TableId; Open("hall"); }));
    }

    private void RenderHistory(Control parent, bool unpaid)
    {
        var orders = state.Orders.Where(order => order.Receipt != null && order.Closed != unpaid).OrderByDescending(order => order.Receipt!.IssuedAt).ToList();
        if (orders.Count == 0)
            parent.Controls.Add(Label(unpaid ? T("Brak rachunków do opłacenia.", "Немає рахунків до оплати.") :
                T("Brak opłaconych zamówień.", "Немає оплачених замовлень."), color: Muted));
        foreach (var order in orders)
        {
            var receipt = order.Receipt!;
            var card = Card(650);
            card.Controls.Add(Label($"{T("Rachunek", "Рахунок")} #{receipt.Id}   ·   {TableName(order.TableId)}   ·   {Money(receipt.Total)}", 13, FontStyle.Bold));
            card.Controls.Add(Label($"{receipt.IssuedAt:dd.MM.yyyy HH:mm}   ·   {(unpaid ? T("Do opłacenia", "Очікує оплати") : T("Opłacono", "Оплачено"))}", color: Muted));
            foreach (var line in order.Lines)
                card.Controls.Add(Label($"{line.Quantity} × {T(line.Polish, line.Ukrainian)}   ·   {Money(line.Total)}"));
            if (unpaid)
                card.Controls.Add(Button(T("Pokaż stolik", "Показати столик"), () => { selected = order.TableId; Open("hall"); }, true));
            parent.Controls.Add(card);
        }
    }
}
