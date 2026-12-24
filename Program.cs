using System.Globalization;

class Shop : Form
{
    const string Brand = "ALUMINIUM ANNOHA", DefaultClient = "CLIENT COMPTOIR";
    static readonly Color Navy = Color.FromArgb(22, 43, 66), Teal = Color.FromArgb(0, 115, 106);
    static readonly Font Body = new("Segoe UI", 10);
    readonly Store db;
    List<Product> catalog = [];
    readonly Panel content = new() { Dock = DockStyle.Fill };
    readonly TableLayoutPanel articles = Page(), sales = Page();
    readonly DataGridView products = Grid(), lines = Grid();
    readonly TextBox filter = Input("Référence ou désignation", 390), client = Input("Nom du client", 300), search = Input("Rechercher un article par référence ou désignation  ·  F3", 510);
    readonly ComboBox type = new() { Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly Label number = Caption(""), total = Caption("", 260);
    readonly ListBox matches = new() { Visible = false, IntegralHeight = false };
    Button save, modify, print, pdf, remove, tabA, tabS;
    Sale current;
    bool dirty, editing, loading;

    [STAThread]
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        ApplicationConfiguration.Initialize();
        using var mutex = new Mutex(true, "Local\\AluminiumAnnoha", out var first);
        if (!first) { MessageBox.Show("Application déjà ouverte."); return; }
        Application.ThreadException += (_, e) => Warn(e.Exception.Message);
        try
        {
            var folder = Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AluminiumAnnoha"));
            using var store = new Store(Path.Combine(folder.FullName, "annoha.db"));
            Application.Run(new Shop(store));
        }
        catch (Exception e) { Warn(e.Message); }
    }
    static void Warn(string msg) => MessageBox.Show(msg, Brand, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    static bool Yes(string msg) => MessageBox.Show(msg, Brand, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    static TextBox Input(string hint, int width) => new() { Width = width, PlaceholderText = hint, MaxLength = 100, Margin = new Padding(3, 6, 7, 3) };
    static Label Caption(string text, int width = 0) => new() { Text = text, AutoSize = width == 0, Width = width, Height = 32, Padding = new Padding(0, 7, 0, 0) };
    static Button Btn(string text, Action action, bool primary = false)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 4, 10, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Teal : Color.White,
            ForeColor = primary ? Color.White : Navy,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += (_, _) => action();
        return b;
    }
    static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        row.Controls.AddRange(controls);
        return row;
    }
    static TableLayoutPanel Page() => new() { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(18, 12, 18, 12) };
    static void Add(TableLayoutPanel page, Control control, int height = 0)
    {
        page.RowStyles.Add(new RowStyle(height == 0 ? SizeType.Percent : SizeType.Absolute, height == 0 ? 100 : height));
        page.Controls.Add(control, 0, page.RowCount++);
    }
    static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        GridColor = Color.FromArgb(230, 236, 240),
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 38,
        ColumnHeadersDefaultCellStyle = new() { BackColor = Navy, ForeColor = Color.White, Padding = new Padding(5, 0, 0, 0) },
        DefaultCellStyle = new() { SelectionBackColor = Color.FromArgb(207, 240, 235), SelectionForeColor = Navy, Padding = new Padding(5, 0, 5, 0) },
        RowTemplate = { Height = 34 },
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    };
    static void Columns(DataGridView grid, params (string text, int weight)[] columns)
    {
        foreach (var (text, w) in columns) grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = text, FillWeight = w, SortMode = DataGridViewColumnSortMode.NotSortable });
    }
    Shop(Store store)
    {
        db = store;
        Text = Brand; Font = Body; ForeColor = Navy; BackColor = Color.FromArgb(242, 246, 249);
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterScreen; ClientSize = new(1140, 720); MinimumSize = new(980, 560);
        var logo = Caption(Brand, 226); logo.ForeColor = Color.White; logo.Font = new Font(Body, FontStyle.Bold);
        tabA = Btn("Gestion des articles", () => Switch(false));
        tabS = Btn("Facturation et bons de livraison", () => Switch(true));
        var top = Row(logo, tabA, tabS, Btn("Sauvegarder la base", Backup));
        top.BackColor = Navy; top.Dock = DockStyle.Top; top.Height = 64; top.Padding = new Padding(18, 10, 0, 0);
        Controls.Add(content); Controls.Add(top);
        content.Controls.AddRange([matches, articles, sales]);
        BuildProducts(); BuildSales(); RefreshProducts(); Open(null); Switch(true);
        FormClosing += (_, e) => e.Cancel = !Discard();
    }
    void Switch(bool sale)
    {
        matches.Hide(); sales.Visible = sale; articles.Visible = !sale;
        tabA.BackColor = sale ? Navy : Teal; tabS.BackColor = sale ? Teal : Navy;
        tabA.ForeColor = tabS.ForeColor = Color.White;
        (sale ? search : filter).Focus();
    }
    void Backup()
    {
        using var dialog = new SaveFileDialog { Filter = "Base SQLite|*.db", FileName = $"Annoha-{DateTime.Now:yyyyMMdd-HHmmss}.db" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        db.Backup(dialog.FileName); MessageBox.Show("Sauvegarde terminée.", Brand);
    }
    static Form Dialog(string title, int w, int h) => new()
    {
        Text = title,
        ClientSize = new(w, h),
        Font = Body,
        StartPosition = FormStartPosition.CenterParent,
        AutoScaleMode = AutoScaleMode.Dpi,
        AutoScaleDimensions = new SizeF(96, 96),
        MinimizeBox = false,
        MaximizeBox = false,
        FormBorderStyle = FormBorderStyle.FixedDialog
    };
    static bool Has(string s, string q) => s.Contains(q.Trim(), StringComparison.CurrentCultureIgnoreCase);
    IEnumerable<Product> FindProducts(string q) => catalog.Where(p => Has(p.Reference, q) || Has(p.Name, q));
    void RefreshProducts()
    {
        catalog = db.Products(); ShowProducts();
    }
    void ShowProducts()
    {
        products.Rows.Clear();
        foreach (var p in FindProducts(filter.Text))
            products.Rows[products.Rows.Add(p.Reference, p.Name, p.Category, p.Buy.ToString("N2"), p.Sell.ToString("N2"))].Tag = p;
    }
    void BuildProducts()
    {
        Columns(products, ("Référence", 16), ("Désignation", 36), ("Catégorie", 18), ("Achat MAD", 15), ("Vente MAD", 15));
        filter.TextChanged += (_, _) => ShowProducts();
        products.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditProduct(false); };
        Add(articles, Row(filter, Btn("Ajouter", () => EditProduct(true), true), Btn("Modifier", () => EditProduct(false)), Btn("Supprimer", () =>
        {
            if (products.CurrentRow?.Tag is Product p && Yes($"Supprimer {p.Reference} — {p.Name} ?")) { db.Delete(p.Id); RefreshProducts(); }
        })), 52);
        Add(articles, products);
    }
    void EditProduct(bool create)
    {
        var p = create ? new Product(0, "", "", "Aluminium", 0, 0) : products.CurrentRow?.Tag as Product;
        if (p == null) return;
        using var d = Dialog(create ? "Nouvel article" : "Modifier l’article", 510, 340);
        var page = Page(); d.Controls.Add(page);
        var code = Input("", 280); code.Text = p.Reference; code.MaxLength = 30;
        var name = Input("", 280); name.Text = p.Name;
        var category = new ComboBox { Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
        category.Items.AddRange(["Aluminium", "Accessoires"]); category.SelectedItem = p.Category;
        var buy = Input("0,00", 160); buy.Text = p.Buy.ToString("F2");
        var sell = Input("0,00", 160); sell.Text = p.Sell.ToString("F2");
        void Field(string title, Control c) => Add(page, Row(Caption(title, 155), c), 50);
        Field("Référence", code); Field("Désignation", name); Field("Catégorie", category); Field("Achat (MAD)", buy); Field("Vente (MAD)", sell);
        var ok = Btn("Enregistrer", () =>
        {
            try { db.Save(new Product(p.Id, code.Text, name.Text, category.Text, Store.Parse(buy.Text), Store.Parse(sell.Text))); d.DialogResult = DialogResult.OK; }
            catch (Exception ex) { Warn(ex.Message); }
        }, true);
        var cancel = Btn("Annuler", d.Close); d.AcceptButton = ok; d.CancelButton = cancel;
        Add(page, Row(ok, cancel), 55);
        if (d.ShowDialog() == DialogResult.OK) { filter.Clear(); RefreshProducts(); }
    }
    void BuildSales()
    {
        type.Items.AddRange(["Bon de livraison", "Facture"]);
        type.SelectedIndexChanged += (_, _) => Changed();
        client.TextChanged += (_, _) => Changed();
        number.Width = 280; number.AutoSize = false;
        Add(sales, Row(type, number, Btn("Nouveau  F2", () => { if (Discard()) Open(null); }), Btn("Historique  F4", History)), 50);
        Add(sales, Row(Caption("Client"), client), 46);
        remove = Btn("Retirer la ligne", () =>
        {
            if (lines.CurrentRow != null) { lines.Rows.Remove(lines.CurrentRow); Changed(); Sum(); }
        });
        Add(sales, Row(search, remove), 47);
        search.TextChanged += (_, _) => Suggest();
        search.GotFocus += (_, _) => Suggest();
        search.LostFocus += (_, _) => BeginInvoke(() => { if (!matches.Focused) matches.Hide(); });
        matches.LostFocus += (_, _) => { if (!search.Focused) matches.Hide(); };
        matches.MouseClick += (_, e) => { if (matches.IndexFromPoint(e.Location) >= 0) Pick(); };
        matches.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Pick(); } };
        search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { matches.Hide(); e.SuppressKeyPress = true; }
            if (!matches.Visible) return;
            if (e.KeyCode is Keys.Down or Keys.Up)
            {
                matches.SelectedIndex = Math.Clamp(matches.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1), 0, matches.Items.Count - 1);
                e.SuppressKeyPress = true;
            }
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Pick(); }
        };
        Columns(lines, ("Référence", 16), ("Désignation", 35), ("Quantité", 13), ("P.U. MAD", 16), ("Montant MAD", 20));
        lines.SelectionMode = DataGridViewSelectionMode.CellSelect;
        lines.EditMode = DataGridViewEditMode.EditOnEnter;
        lines.CellValidating += (_, e) =>
        {
            if (loading || !editing || e.ColumnIndex is not (2 or 3)) return;
            try { Store.Parse(e.FormattedValue?.ToString() ?? "", e.ColumnIndex == 2); }
            catch (ArgumentException ex) { e.Cancel = true; lines.Rows[e.RowIndex].ErrorText = ex.Message; total.Text = e.ColumnIndex == 2 ? "Quantité invalide" : "Prix invalide"; total.ForeColor = Color.Firebrick; }
        };
        lines.CellEndEdit += (_, e) => { lines.Rows[e.RowIndex].ErrorText = ""; Sum(); };
        lines.CellValueChanged += (_, e) =>
        {
            if (loading || e.RowIndex < 0 || e.ColumnIndex is not (2 or 3)) return;
            var row = lines.Rows[e.RowIndex]; row.Cells[4].Value = Read(row).Amount.ToString("N2"); Changed(); Sum();
        };
        Add(sales, lines);
        save = Btn("Valider  Ctrl+S", ValidateSale, true); modify = Btn("Modifier", () => SetEditing(true));
        print = Btn("Imprimer", () => Printing.Run(current, false)); pdf = Btn("Exporter PDF", () => Printing.Run(current, true));
        total.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        Add(sales, Row(save, modify, print, pdf, total), 52);
    }
    void Changed() { if (!loading && editing) dirty = true; }
    void Suggest()
    {
        matches.Hide();
        if (!editing || string.IsNullOrWhiteSpace(search.Text)) return;
        matches.Items.Clear();
        matches.Items.AddRange(FindProducts(search.Text).OrderByDescending(x => x.Reference.Equals(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).Take(40).ToArray());
        if (matches.Items.Count == 0) return;
        var pt = content.PointToClient(search.PointToScreen(new Point(0, search.Height)));
        matches.SetBounds(pt.X, pt.Y, search.Width, Math.Min(matches.ItemHeight * Math.Min(8, matches.Items.Count) + 6, content.Height - pt.Y));
        matches.SelectedIndex = 0; matches.Show(); matches.BringToFront();
    }
    void Pick()
    {
        if (matches.SelectedItem is not Product p) return;
        AddItem(new(p.Reference, p.Name, 1, p.Sell));
        lines.CurrentCell = lines.Rows[lines.Rows.Count - 1].Cells[2];
        Changed(); Sum(); search.Clear(); search.Focus();
    }
    void AddItem(Item i) => lines.Rows.Add(i.Reference, i.Name, i.Qty.ToString("0.###"), i.Price.ToString("F2"), i.Amount.ToString("N2"));
    static Item Read(DataGridViewRow row)
    {
        string Value(int i) => row.Cells[i].Value?.ToString() ?? "";
        return new(Value(0), Value(1), Store.Parse(Value(2), true), Store.Parse(Value(3)));
    }
    List<Item> Items() => lines.Rows.Cast<DataGridViewRow>().Select(Read).ToList();
    void Sum() { total.ForeColor = Teal; total.Text = $"Total   {Items().Sum(i => i.Amount):N2} MAD"; }
    bool Discard() => !(dirty || lines.IsCurrentCellDirty) || Yes("Abandonner les modifications non validées ?");
    void SetEditing(bool enabled)
    {
        editing = enabled;
        search.Enabled = client.Enabled = remove.Enabled = save.Enabled = enabled;
        type.Enabled = enabled && current == null;
        modify.Enabled = print.Enabled = pdf.Enabled = !enabled;
        lines.ReadOnly = !enabled;
        for (int i = 0; i < 5; i++)
        {
            lines.Columns[i].ReadOnly = !enabled || i is not (2 or 3);
            lines.Columns[i].DefaultCellStyle.BackColor = enabled && i is 2 or 3 ? Color.FromArgb(236, 249, 248) : Color.White;
        }
        if (enabled) search.Focus();
    }
    void Open(Sale s)
    {
        loading = true; current = s;
        lines.CancelEdit(); lines.Rows.Clear(); search.Clear();
        client.Text = s?.Client ?? DefaultClient; type.SelectedIndex = s?.Type == "FA" ? 1 : 0;
        number.Text = s == null ? $"Nouveau   ·   {DateTime.Now:dd/MM/yyyy}" : $"{s.Number}   ·   {s.Date}";
        if (s != null) foreach (var i in s.Items) AddItem(i);
        SetEditing(s == null); Sum(); loading = dirty = false;
    }
    void ValidateSale()
    {
        if (!editing || !lines.EndEdit()) return;
        if (lines.Rows.Count == 0) { Warn("Ajoutez au moins un article."); return; }
        Open(db.Save(new Sale(current?.Id ?? 0, type.SelectedIndex == 0 ? "BL" : "FA", current?.Date ?? DateTime.Now.ToString("dd/MM/yyyy"),
            string.IsNullOrWhiteSpace(client.Text) ? DefaultClient : client.Text.Trim(), Items())));
    }
    void History()
    {
        using var d = Dialog("Historique des ventes", 820, 530);
        var page = Page(); d.Controls.Add(page);
        var q = Input("Numéro, date ou client", 420);
        var grid = Grid(); Columns(grid, ("Numéro", 20), ("Date", 20), ("Client", 38), ("Total MAD", 22));
        var list = db.History().ToList();
        void Fill()
        {
            grid.Rows.Clear();
            foreach (var s in list.Where(s => Has(s.Number, q.Text) || Has(s.Client, q.Text) || Has(s.Date, q.Text)))
                grid.Rows[grid.Rows.Add(s.Number, s.Date, s.Client, s.Total.ToString("N2"))].Tag = s;
        }
        void SelectSale()
        {
            if (grid.CurrentRow?.Tag is Sale s && Discard()) { Open(s); d.Close(); }
        }
        q.TextChanged += (_, _) => Fill(); grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) SelectSale(); };
        var ok = Btn("Ouvrir", SelectSale, true); d.AcceptButton = ok;
        Add(page, Row(q, ok), 50); Add(page, grid); Fill(); d.ShowDialog();
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (key == (Keys.Control | Keys.F)) { (sales.Visible ? search : filter).Focus(); return true; }
        if (sales.Visible)
        {
            if (key == Keys.F2) { if (Discard()) Open(null); return true; }
            if (key == Keys.F3) { search.Focus(); return true; }
            if (key == Keys.F4) { History(); return true; }
            if (key == (Keys.Control | Keys.S)) { ValidateSale(); return true; }
            if (key == (Keys.Control | Keys.P)) { print.PerformClick(); return true; }
        }
        return base.ProcessCmdKey(ref msg, key);
    }
}
