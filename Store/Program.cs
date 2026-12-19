using Microsoft.Data.SqlClient;
using System.Data;
using WSUniversalLib;

class Store : Form
{
    static SqlConnection db;
    static SqlTransaction transaction;
    const string Database = "ObuvDemo";
    static string shots;
    static readonly Color green = Color.FromArgb(127, 255, 0);
    static readonly Color accent = Color.FromArgb(0, 250, 154);
    int role;
    string user;
    FlowLayoutPanel list;
    TextBox search;
    ComboBox supplier, sort;
    bool admin => role == 1;
    bool staff => role is 1 or 2;

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        try
        {
            shots = args.Length == 2 && args[0] == "--test" ? Path.GetFullPath(args[1]) : null;
            string server = Environment.GetEnvironmentVariable("OBUV_SERVER") ?? @".\SQLEXPRESS";
            var settings = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = shots == null ? Database : "master",
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 8,
                Pooling = false
            };
            using var connection = new SqlConnection(settings.ConnectionString);
            db = connection;
            db.Open();
            if (shots == null)
            {
                using var window = new Store();
                window.Login();
                Application.Run(window);
            }
            else RunTests();
        }
        catch (Exception e)
        {
            if (shots != null) throw;
            MessageBox.Show(e.Message, "Ошибка запуска");
        }
    }

    static DataTable Query(string sql, params object[] values)
    {
        using var cmd = db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("@p" + i, values[i] ?? DBNull.Value);
        using var reader = cmd.ExecuteReader();
        var table = new DataTable();
        for (int i = 0; i < reader.FieldCount; i++) table.Columns.Add(reader.GetName(i), typeof(object));
        while (reader.Read())
        {
            var cells = new object[reader.FieldCount];
            reader.GetValues(cells);
            table.Rows.Add(cells);
        }
        return table;
    }

    static T Add<T>(Control parent, T c, int x, int y, int w, int h, string text = "") where T : Control
    {
        c.Text = text;
        c.SetBounds(x, y, w, h);
        parent.Controls.Add(c);
        return c;
    }
    static Label Caption(Control p, string s, int x, int y, int w, int h = 28, float size = 12, FontStyle style = FontStyle.Regular)
        => Add(p, new Label { Font = new Font("Times New Roman", size, style), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, x, y, w, h, s);
    static Button ActionButton(Control p, string s, int x, int y, int w, Action run, bool primary = false)
    {
        var b = Add(p, new Button { BackColor = primary ? accent : Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }, x, y, w, 34, s);
        b.FlatAppearance.BorderColor = Color.DarkSlateGray;
        b.Click += (_, _) =>
        {
            try { run(); }
            catch (Exception e) { if (shots != null) throw;
                MessageBox.Show(e.Message, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        return b;
    }
    static ComboBox SelectBox(Control p, int x, int y, int w, IEnumerable<string> options)
    {
        var box = Add(p, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, x, y, w, 30);
        box.Items.AddRange(options.ToArray());
        box.SelectedIndex = 0;
        return box;
    }
    static void Picture(Control p, string file, int x, int y, int w, int h)
    {
        var path = Path.Combine("Images", file);
        if (!File.Exists(path)) path = "Images/picture.png";
        using var source = Image.FromFile(path);
        var pic = Add(p, new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Image = new Bitmap(source), BackColor = Color.White }, x, y, w, h);
        pic.Disposed += (_, _) => pic.Image.Dispose();
    }
    static void Clear(Control p)
    {
        while (p.Controls.Count > 0) p.Controls[0].Dispose();
    }
    void Page(string title, int w, int h)
    {
        Clear(this);
        Text = "ООО «Обувь»  •  " + title;
        AutoScaleMode = AutoScaleMode.None;
        Font = new Font("Times New Roman", 12);
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Icon = new Icon("Images/Icon.ico");
        ClientSize = new Size(w, h);
        CenterToScreen();
        var bar = Add(this, new Panel { BackColor = green }, 0, 0, w, 64);
        Picture(bar, "Icon.png", 14, 6, 56, 52);
        Caption(bar, title, 84, 6, 300, 52, 19, FontStyle.Bold);
        if (w > 500)
        {
            Caption(bar, user, 390, 5, 450, 54).TextAlign = ContentAlignment.MiddleRight;
            ActionButton(bar, "Выйти", 860, 15, 104, Login);
        }
    }
    bool Authenticate(string login, string password)
    {
        var users = Query("SELECT * FROM UserAccount WHERE Login=@p0 AND Password=@p1 AND DATALENGTH(Password)=DATALENGTH(@p1)", login.Trim(), password);
        if (users.Rows.Count == 0) return false;
        var r = users.Rows[0];
        role = Convert.ToInt32(r["RoleId"]);
        user = new[] { "", "Администратор", "Менеджер", "Клиент" }[role] + "  •  " + r["FullName"];
        return true;
    }
    void Login()
    {
        role = 0;
        user = "Гость";
        Page("ООО «Обувь»", 420, 385);
        Caption(this, "Вход в систему", 38, 83, 320, 36, 17, FontStyle.Bold);
        Caption(this, "Логин", 40, 126, 200);
        var login = Add(this, new TextBox(), 40, 154, 340, 30);
        Caption(this, "Пароль", 40, 188, 200);
        var pass = Add(this, new TextBox { UseSystemPasswordChar = true }, 40, 216, 340, 30);
        var error = Caption(this, "", 40, 246, 350);
        error.ForeColor = Color.Firebrick;
        AcceptButton = ActionButton(this, "Войти", 40, 281, 340, () =>
        {
            if (Authenticate(login.Text, pass.Text)) Catalog();
            else error.Text = "Неверный логин или пароль. Повторите ввод.";
        }, true);
        ActionButton(this, "Продолжить как гость", 40, 325, 340, Catalog);
    }
    void Catalog()
    {
        AcceptButton = null;
        Page("Каталог обуви", 980, 642);
        if (staff)
        {
            search = Add(this, new TextBox { PlaceholderText = "Поиск по товарам" }, 16, 81, 225, 30);
            supplier = SelectBox(this, 251, 81, 175, Names("Supplier").Prepend("Все поставщики"));
            sort = SelectBox(this, 437, 81, 198, new[] { "По умолчанию", "Остаток ↑", "Остаток ↓" });
            ActionButton(this, "Заказы", 650, 77, 125, Orders);
            if (admin) ActionButton(this, "Добавить товар", 785, 77, 178, () => Edit(false, null), true);
            search.TextChanged += (_, _) => Products();
            supplier.SelectedIndexChanged += (_, _) => Products();
            sort.SelectedIndexChanged += (_, _) => Products();
        }
        int top = staff ? 122 : 76;
        list = Add(this, new FlowLayoutPanel { AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown }, 12, top, 964, 635 - top);
        Products();
    }
    static IEnumerable<string> Names(string table) => Query("SELECT Name FROM " + table).Rows.Cast<DataRow>().Select(r => r[0].ToString());
    void Products()
    {
        list.SuspendLayout();
        Clear(list);
        var rows = Query(@"SELECT p.*, s.Name Supplier, m.Name Maker,
            c.Name Category, st.Total, st.Sizes
            FROM dbo.Product p
            JOIN dbo.Supplier s ON p.SupplierId=s.Id
            JOIN dbo.Maker m ON p.MakerId=m.Id
            JOIN dbo.Category c ON p.CategoryId=c.Id
            JOIN (SELECT Article, SUM(CAST(Qty AS bigint)) Total,
                STRING_AGG(CONCAT(CONVERT(nvarchar(max),Size), N' × ',Qty),N'     ')
                WITHIN GROUP (ORDER BY Size) Sizes
                FROM dbo.Stock GROUP BY Article) st ON st.Article=p.Article
            ORDER BY CASE WHEN p.Photo IS NULL OR p.Photo='' THEN 1 ELSE 0 END,
                TRY_CONVERT(int, LEFT(p.Photo, CHARINDEX('.',p.Photo+'.')-1)),p.Article").Rows.Cast<DataRow>();
        if (staff)
        {
            var words = search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            rows = rows.Where(r => (supplier.SelectedIndex == 0 || supplier.Text == r["Supplier"].ToString()) && words.All(w => string.Join(" ", r.ItemArray).Contains(w, StringComparison.CurrentCultureIgnoreCase)));
            if (sort.SelectedIndex > 0) rows = rows.OrderBy(r => Convert.ToInt64(r["Total"]) * (sort.SelectedIndex == 1 ? 1 : -1));
        }
        foreach (var r in rows)
        {
            decimal price = Convert.ToDecimal(r["Price"]);
            decimal discount = Convert.ToDecimal(r["Discount"]);
            var panel = Card(Convert.ToInt64(r["Total"]) == 0 ? Color.LightBlue : discount > 15 ? Color.SeaGreen : Color.White);
            Picture(panel, r["Photo"].ToString(), 9, 9, 142, 128);
            Caption(panel, $"{r["Category"]}  /  {r["Name"]}     ·     {r["Article"]}", 166, 5, 555, 28, 14, FontStyle.Bold);
            Caption(panel, r["Description"].ToString(), 166, 33, 553, 42);
            Caption(panel, $"Производитель  {r["Maker"]}     •     Поставщик  {r["Supplier"]}", 166, 76, 555);
            Caption(panel, $"На складе  {r["Total"]} {r["Unit"]}     |     Размеры  {r["Sizes"]}", 166, 106, 555);
            Caption(panel, $"Скидка {discount:0.##} %", 733, 7, 190, 26, 13, FontStyle.Bold);
            if (discount > 0) Caption(panel, $"{price:0.##} ₽", 733, 36, 85, 27, 12, FontStyle.Strikeout).ForeColor = Color.Red;
            Caption(panel, $"{price * (1 - discount / 100):0.00} ₽", discount > 0 ? 816 : 733, 36, 111, 27, 13, FontStyle.Bold);
            if (staff) ActionButton(panel, "Закупка", 733, 69, 186, () => Calculate(r));
            if (admin) ActionButton(panel, "Изменить", 733, 108, 186, () => Edit(false, r), true);
        }
        if (list.Controls.Count == 0) Caption(list, "По запросу ничего не найдено.", 0, 0, 500);
        list.ResumeLayout();
    }
    Panel Card(Color color) => Add(list, new Panel { BackColor = color, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(3, 3, 3, 6) }, 0, 0, 934, 150);
    Form Dialog(string title, int height)
    {
        var f = new Form { Text = title, Icon = Icon, Font = Font, BackColor = Color.White, ClientSize = new Size(605, height), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent };
        Caption(f, "   " + title, 0, 0, 605, 46, 16, FontStyle.Bold).BackColor = green;
        return f;
    }
    void Calculate(DataRow r)
    {
        using var f = Dialog("Расчёт закупки • " + r["Article"], 230);
        Caption(f, "Количество товара", 25, 65, 215);
        var count = Add(f, new NumericUpDown { Minimum = 1, Maximum = 1000000, Value = 1 }, 245, 65, 200, 30);
        var result = Caption(f, "", 25, 165, 555);
        ActionButton(f, "Рассчитать", 245, 110, 200, () =>
        {
            var n = Calculation.GetQuantityForOrder(Convert.ToInt32(r["CategoryId"]), Convert.ToInt32(r["SupplierId"]), (int)count.Value, Convert.ToSingle(r["Price"]), Convert.ToSingle(r["Discount"]));
            result.Text = n < 0 ? "Проверьте параметры расчёта." : $"Объём закупки с запасом — {n} усл. ед.";
        }, true);
        f.ShowDialog(this);
    }
    void Orders()
    {
        if (!staff) return;
        Page("Заказы", 980, 642);
        ActionButton(this, "Назад к товарам", 16, 77, 190, Catalog);
        if (admin) ActionButton(this, "Добавить заказ", 777, 77, 185, () => Edit(true, null), true);
        list = Add(this, new FlowLayoutPanel { AutoScroll = true, WrapContents = false, FlowDirection = FlowDirection.TopDown }, 12, 122, 964, 510);
        foreach (DataRow r in Query(@"SELECT o.Id, CONVERT(char(10),o.Created,23) Created,
            CONVERT(char(10),o.Delivery,23) Delivery, o.PickupId,o.UserId,o.Code,o.StatusId,
            u.FullName,p.Name Address,s.Name Status,lines.Items
            FROM dbo.Orders o
            JOIN dbo.UserAccount u ON u.Id=o.UserId
            JOIN dbo.Pickup p ON p.Id=o.PickupId
            JOIN dbo.Status s ON s.Id=o.StatusId
            JOIN (SELECT OrderId,
                STRING_AGG(CONCAT(CONVERT(nvarchar(max),Article),N' × ',Qty),N', ')
                WITHIN GROUP (ORDER BY Article) Items
                FROM dbo.OrderItem GROUP BY OrderId) lines ON lines.OrderId=o.Id
            ORDER BY o.Id DESC").Rows)
        {
            var panel = Card(Color.White);
            Caption(panel, $"Заказ № {r["Id"]}    /    {r["Status"]}     •     {r["FullName"]}", 16, 6, 725, 28, 14, FontStyle.Bold);
            Caption(panel, $"Оформлен  {(r.IsNull("Created") ? "дата неизвестна" : r["Created"])}      Доставка  {r["Delivery"]}      Код  {r["Code"]}", 16, 39, 730);
            Caption(panel, r["Address"].ToString(), 16, 70, 730);
            var items = Caption(panel, r["Items"].ToString(), 16, 100, 895, 40);
            items.Click += (_, _) => MessageBox.Show(items.Text, "Состав заказа");
            if (admin) ActionButton(panel, "Изменить", 733, 16, 180, () => Edit(true, r), true);
        }
    }
    static void Atomic(Action changes)
    {
        using var tx = db.BeginTransaction();
        transaction = tx;
        try
        {
            changes();
            tx.Commit();
        }
        catch
        {
            if (tx.Connection != null) tx.Rollback();
            throw;
        }
        finally
        {
            transaction = null;
        }
    }
    void Edit(bool order, DataRow row)
    {
        if (!admin) return;
        using var f = Dialog((row == null ? "Добавление" : "Редактирование") + (order ? " заказа" : " товара"), order ? 460 : 587);
        string Field(string key) => row?[key].ToString() ?? "";
        int y = 57;
        TextBox Input(string title, string value, bool locked = false)
        {
            Caption(f, title, 18, y, 198);
            var box = Add(f, new TextBox { ReadOnly = locked }, 220, y, 365, 28, value);
            y += 38;
            return box;
        }
        ComboBox Pick(string title, string table, string key, string col = "Name")
        {
            Caption(f, title, 18, y, 198);
            var data = Query($"SELECT Id,{col} FROM {table}");
            var box = SelectBox(f, 220, y, 365, data.Rows.Cast<DataRow>().Select(r => r[1].ToString()));
            box.Tag = data;
            for (int i = 0; i < data.Rows.Count; i++) if (data.Rows[i][0].ToString() == Field(key)) box.SelectedIndex = i;
            y += 38;
            return box;
        }
        object Id(ComboBox b) => ((DataTable)b.Tag).Rows[b.SelectedIndex][0];
        Action save;
        string original = Field(order ? "Id" : "Article");
        string oldPhoto = order ? "" : Field("Photo");
        string chosen = null;
        if (order)
        {
            if (row != null) Input("Номер заказа", original, true);
            var date = Input("Дата заказа", row == null ? DateTime.Today.ToString("yyyy-MM-dd") : Field("Created"));
            var delivery = Input("Дата доставки", row == null ? DateTime.Today.AddDays(3).ToString("yyyy-MM-dd") : Field("Delivery"));
            var point = Pick("Пункт выдачи", "Pickup", "PickupId");
            var customer = Pick("Клиент", "UserAccount", "UserId", "FullName");
            var code = Input("Код получения", Field("Code"));
            var status = Pick("Статус", "Status", "StatusId");
            if (row == null) status.SelectedItem = "Новый";
            var items = Input("Артикул × количество", Field("Items"));
            Caption(f, "Пример состава заказа     А112Т4 × 2, F635R4 × 1", 18, y, 550);
            save = () =>
            {
                if (!DateOnly.TryParse(delivery.Text, out var end) || !int.TryParse(code.Text, out var number) || number <= 0)
                    throw new Exception("Укажите дату доставки и положительный целый код.");
                string start = null;
                if (row == null || !row.IsNull("Created") || date.Text.Trim() != "")
                {
                    if (!DateOnly.TryParse(date.Text, out var begin) || begin > end) throw new Exception("Проверьте даты. Доставка не может быть раньше заказа.");
                    start = begin.ToString("yyyy-MM-dd");
                }
                var key = original;
                if (row == null)
                {
                    key = Query(@"INSERT INTO dbo.Orders
                        (Created,Delivery,PickupId,UserId,Code,StatusId)
                        OUTPUT INSERTED.Id VALUES(@p0,@p1,@p2,@p3,@p4,@p5)",
                        start, end.ToString("yyyy-MM-dd"), Id(point), Id(customer), number, Id(status))
                        .Rows[0][0].ToString();
                }
                else
                {
                    Query("UPDATE Orders SET Created=@p0, Delivery=@p1, PickupId=@p2, UserId=@p3, Code=@p4, StatusId=@p5 WHERE Id=@p6", start, end.ToString("yyyy-MM-dd"), Id(point), Id(customer), number, Id(status), key);
                    Query("DELETE FROM OrderItem WHERE OrderId=@p0", key);
                }
                foreach (var (article, qty) in Pairs(items.Text))
                {
                    if (qty == 0 || Query("SELECT 1 FROM Product WHERE Article=@p0", article).Rows.Count == 0)
                        throw new Exception("Проверьте артикул и количество — " + article);
                    Query("INSERT INTO OrderItem VALUES(@p0,@p1,@p2)", key, article, qty);
                }
            };
        }
        else
        {
            var article = Input("Артикул", original, row != null);
            var name = Input("Наименование", Field("Name"));
            var category = Pick("Категория", "Category", "CategoryId");
            var maker = Pick("Производитель", "Maker", "MakerId");
            var provider = Pick("Поставщик", "Supplier", "SupplierId");
            var unit = Input("Единица измерения", row == null ? "шт." : Field("Unit"));
            var price = Input("Цена, ₽", Field("Price"));
            var discount = Input("Скидка, %", row == null ? "0" : Field("Discount"));
            var range = Input("Размерный ряд", Field("SizeRange"));
            var sizes = Input("Размер × остаток", Field("Sizes").Replace("     ", ", "));
            sizes.PlaceholderText = "37 × 2, 38 × 4";
            var desc = Input("Описание", Field("Description"));
            var photo = Caption(f, oldPhoto, 220, y, 360);
            ActionButton(f, "Выбрать фото", 18, y, 183, () =>
            {
                using var open = new OpenFileDialog { Filter = "Фото|*.png;*.jpg;*.jpeg" };
                if (open.ShowDialog() == DialogResult.OK)
                {
                    chosen = open.FileName;
                    photo.Text = open.SafeFileName;
                }
            });
            save = () =>
            {
                string key = article.Text.Trim();
                if (new[] { article, name, range, unit, desc }.Any(b => string.IsNullOrWhiteSpace(b.Text)) || key.IndexOfAny(new[] { ',', '×', '*' }) >= 0)
                    throw new Exception("Заполните все текстовые поля. Не используйте запятую, × или * в артикуле.");
                decimal cost = Number(price.Text);
                decimal off = Number(discount.Text);
                if (cost <= 0 || off < 0 || off >= 100) throw new Exception("Нужна положительная цена и скидка от 0 до 100 % (не включая 100).");
                string file = chosen == null ? oldPhoto : Guid.NewGuid() + ".png";
                if (row == null && Query("SELECT 1 FROM Product WHERE Article=@p0", key).Rows.Count != 0) throw new Exception("Такой артикул уже есть.");
                string statement = row == null
                    ? @"INSERT INTO dbo.Product
                        (Article,Name,Unit,Price,SupplierId,MakerId,CategoryId,Discount,SizeRange,Description,Photo)
                        VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10)"
                    : @"UPDATE dbo.Product SET Name=@p1,Unit=@p2,Price=@p3,
                        SupplierId=@p4,MakerId=@p5,CategoryId=@p6,Discount=@p7,
                        SizeRange=@p8,Description=@p9,Photo=@p10 WHERE Article=@p0";
                Query(statement,
                    key, name.Text.Trim(), unit.Text.Trim(), cost, Id(provider), Id(maker), Id(category), off, range.Text, desc.Text, file);
                Query("DELETE FROM Stock WHERE Article=@p0", key);
                foreach (var (size, qty) in Pairs(sizes.Text))
                {
                    if (!int.TryParse(size, out var n) || n <= 0) throw new Exception("Размер должен быть целым положительным числом.");
                    Query("INSERT INTO Stock VALUES(@p0,@p1,@p2)", key, n, qty);
                }
                if (chosen != null)
                {
                    using var img = Image.FromFile(chosen);
                    double k = Math.Min(300.0 / img.Width, 200.0 / img.Height);
                    using var scaled = new Bitmap(img, Math.Max(1, (int)(k * img.Width)), Math.Max(1, (int)(k * img.Height)));
                    scaled.Save("Images/" + file, System.Drawing.Imaging.ImageFormat.Png);
                }
            };
        }
        void Finish(bool remove)
        {
            if (!order && (remove || chosen != null) && oldPhoto != "" && Query("SELECT 1 FROM Product WHERE Photo=@p0", oldPhoto).Rows.Count == 0)
            {
                try { File.Delete("Images/" + Path.GetFileName(oldPhoto)); } catch (IOException) { }
            }
            f.Close();
            if (order) Orders();
            else Products();
        }
        int bottom = f.ClientSize.Height - 52;
        if (row != null) ActionButton(f, "Удалить", 18, bottom, 144, () =>
        {
            if (!order && Query("SELECT 1 FROM OrderItem WHERE Article=@p0", original).Rows.Count > 0) throw new Exception("Товар входит в заказ. Удаление невозможно.");
            if (MessageBox.Show("Удалить запись " + original + "?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Atomic(() =>
            {
                if (!order) Query("DELETE FROM Stock WHERE Article=@p0", original);
                Query(order ? "DELETE FROM Orders WHERE Id=@p0" : "DELETE FROM Product WHERE Article=@p0", original);
            });
            Finish(true);
        }).ForeColor = Color.Firebrick;
        ActionButton(f, "Отмена", 273, bottom, 135, f.Close);
        ActionButton(f, "Сохранить", 422, bottom, 160, () => { Atomic(save);
            Finish(false); }, true);
        if (shots != null)
        {
            f.Show();
            if (row != null) SaveShot(f, order ? "order" : "product");
            if (row == null)
            {
                var fields = f.Controls.OfType<TextBox>().ToArray();
                if (order)
                {
                    fields[2].Text = "777";
                    fields[3].Text = "F635R4 * 3";
                }
                else
                {
                    string[] sample = { "TEST", "Тест", "шт.", "100", "10", "37-39", "38 * 5", "Проверка" };
                    for (int i = 0; i < sample.Length; i++) fields[i].Text = sample[i];
                }
            }
            Atomic(save);
            f.Close();
        }
        else f.ShowDialog(this);
    }
    static decimal Number(string s)
    {
        if (!decimal.TryParse(s.Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var n)) throw new Exception("Введите неотрицательное число.");
        return n;
    }
    static IEnumerable<(string, int)> Pairs(string input)
    {
        var seen = new HashSet<string>();
        foreach (var part in input.Split(','))
        {
            var pair = part.Split(new[] { '×', '*' }, StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || !seen.Add(pair[0]) || !int.TryParse(pair[1], out var qty) || qty < 0) throw new Exception("Введите пары через запятую без повторов. Используйте знак × или * и целое количество.");
            yield return (pair[0], qty);
        }
    }
    static void SaveShot(Form f, string name)
    {
        Application.DoEvents();
        using var b = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(b, new Rectangle(Point.Empty, f.Size));
        b.Save(Path.Combine(shots, name + ".png"));
    }
    // Tests use an isolated database and never change the working catalog.
    static void RunTests()
    {
        Directory.CreateDirectory(shots);
        using var script = typeof(Store).Assembly.GetManifestResourceStream("Store.sql");
        using var reader = new StreamReader(script);
        var schema = reader.ReadToEnd().Split("-- Schema and seed")[1];
        var testDb = "ObuvTest_" + Guid.NewGuid().ToString("N");
        Query($"CREATE DATABASE [{testDb}]");
        try
        {
            db.ChangeDatabase(testDb);
            Query(schema);
            Query("SET XACT_ABORT OFF");
            using var window = new Store();
            window.Login();
            window.Check();
        }
        finally
        {
            db.ChangeDatabase("master");
            Query($"DROP DATABASE [{testDb}]");
        }
    }
    void Check()
    {
        Show();
        SaveShot(this, "login");
        ((Button)AcceptButton).PerformClick();
        SaveShot(this, "error");
        Catalog();
        SaveShot(this, "guest");
        foreach (int id in new[] { 3, 2, 1 })
        {
            Login();
            var r = Query("SELECT * FROM UserAccount WHERE RoleId=@p0", id).Rows[0];
            if (!Authenticate(r["Login"].ToString(), r["Password"].ToString()) || role != id) throw new Exception();
            Catalog();
            if (id == 2) sort.SelectedIndex = 1;
            SaveShot(this, "role" + id);
            if (admin)
            {
                search.Text = "K358H6";
                SaveShot(this, "discount");
                search.Text = "Тапочки";
                sort.SelectedIndex = 1;
                SaveShot(this, "filter");
                search.Text = "";
                sort.SelectedIndex = 0;
                ((Button)list.Controls[0].Controls.Cast<Control>().First(x => x.Text == "Изменить")).PerformClick();
            }
            if (staff)
            {
                Orders();
                SaveShot(this, "orders" + id);
                if (admin) ((Button)list.Controls[0].Controls.Cast<Control>().First(x => x.Text == "Изменить")).PerformClick();
            }
        }
        Edit(false, null);
        Edit(true, null);
        if (Query("SELECT * FROM Stock WHERE Article='TEST' AND Qty=5").Rows.Count != 1 ||
            Query("SELECT * FROM Orders WHERE Code=777").Rows.Count != 1) throw new Exception("Insert");
        Atomic(() =>
        {
            Query("DELETE FROM Orders WHERE Code=777");
            Query("DELETE FROM Stock WHERE Article='TEST'");
            Query("DELETE FROM Product WHERE Article='TEST'");
        });
        try
        {
            Atomic(() =>
            {
                Query("DELETE FROM Stock WHERE Article='F635R4'");
                Query("DELETE FROM Product WHERE Article='F635R4'");
            });
            throw new Exception("FK");
        }
        catch (SqlException ex) when (ex.Number == 547) { }
        if (Query("SELECT * FROM Stock").Rows.Count != 50 || Query("DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS").Rows.Count != 0) throw new Exception("Rollback");
        foreach (var test in new[] { (1, 1, 15, 200f, 10f, 6217), (2, 2, 1, 100f, 0f, 453), (3, 1, 15, 200f, 10f, -1), (1, 3, 1, 100f, 0f, -1), (1, 1, 0, 50f, 5f, -1), (1, 1, 1, -1f, 0f, -1), (1, 1, 1, 10f, 100f, -1) })
        {
            int result = Calculation.GetQuantityForOrder(test.Item1, test.Item2, test.Item3, test.Item4, test.Item5);
            if (result != test.Item6) throw new Exception(test + " " + result);
        }
        File.WriteAllText(Path.Combine(shots, "tests.txt"), "PASS: SQL Server, login, guest, client, manager, admin, products, orders, insert, update, delete, FK rollback, 7 DLL checks");
        Close();
    }
}



