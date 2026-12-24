using Microsoft.Data.Sqlite;
using System.Text.Json;
using System.Globalization;

record Product(long Id, string Reference, string Name, string Category, decimal Buy, decimal Sell)
{
    public override string ToString() => $"{Reference}   ·   {Name}    —    {Sell:N2} MAD";
}
record Item(string Reference, string Name, decimal Qty, decimal Price)
{
    public decimal Amount => decimal.Round(Qty * Price, 2, MidpointRounding.AwayFromZero);
}
record Sale(long Id, string Type, string Date, string Client, List<Item> Items)
{
    public string Number => $"{Type}-{Id:D6}";
    public decimal Total => Items.Sum(x => x.Amount);
}
class Store : IDisposable
{
    readonly SqliteConnection db;
    public Store(string path)
    {
        db = new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        db.Open();
        using var cmd = Command("""
            CREATE TABLE IF NOT EXISTS products(id INTEGER PRIMARY KEY, ref TEXT UNIQUE, name TEXT, category TEXT, buy INTEGER, sell INTEGER);
            CREATE TABLE IF NOT EXISTS sales(id INTEGER PRIMARY KEY AUTOINCREMENT, type TEXT, day TEXT, client TEXT, items TEXT);
            """);
        cmd.ExecuteNonQuery();
    }
    SqliteCommand Command(string sql, params object[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        for (int i = 0; i < values.Length; i++) cmd.Parameters.AddWithValue("$" + i, values[i]);
        return cmd;
    }
    public static decimal Parse(string value, bool quantity = false)
    {
        if (!decimal.TryParse(value.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)
           || n > 99999999 || (quantity && n == 0) || decimal.Round(n, quantity ? 3 : 2) != n)
            throw new ArgumentException(quantity ? "Quantité positive requise (3 décimales maximum)." : "Prix positif ou nul requis (2 décimales maximum).");
        return n;
    }
    public List<Product> Products()
    {
        using var cmd = Command("SELECT * FROM products ORDER BY ref");
        using var r = cmd.ExecuteReader();
        List<Product> list = [];
        while (r.Read()) list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt64(4) / 100m, r.GetInt64(5) / 100m));
        return list;
    }
    public void Save(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.Reference) || string.IsNullOrWhiteSpace(p.Name)) throw new ArgumentException("Référence et désignation obligatoires.");
        using var cmd = Command(p.Id == 0 ? "INSERT INTO products(ref,name,category,buy,sell) VALUES($0,$1,$2,$3,$4)" :
            "UPDATE products SET ref=$0,name=$1,category=$2,buy=$3,sell=$4 WHERE id=$5",
            p.Reference.Trim().ToUpperInvariant(), p.Name.Trim(), p.Category, (long)(100 * p.Buy), (long)(100 * p.Sell), p.Id);
        try { cmd.ExecuteNonQuery(); }
        catch (SqliteException e) when (e.SqliteExtendedErrorCode == 2067) { throw new ArgumentException("Cette référence existe déjà."); }
    }
    public void Delete(long id)
    {
        using var cmd = Command("DELETE FROM products WHERE id=$0", id);
        cmd.ExecuteNonQuery();
    }
    public Sale Save(Sale sale)
    {
        if (sale.Items.Count == 0) throw new ArgumentException("Ajoutez au moins un article.");
        using var cmd = Command(sale.Id == 0 ? "INSERT INTO sales(type,day,client,items) VALUES($0,$1,$2,$3) RETURNING id" :
            "UPDATE sales SET type=$0,day=$1,client=$2,items=$3 WHERE id=$4 RETURNING id",
            sale.Type, sale.Date, sale.Client, JsonSerializer.Serialize(sale.Items), sale.Id);
        return sale with { Id = (long)cmd.ExecuteScalar() };
    }
    public IEnumerable<Sale> History()
    {
        using var cmd = Command("SELECT * FROM sales ORDER BY id DESC");
        using var r = cmd.ExecuteReader();
        while (r.Read()) yield return new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), JsonSerializer.Deserialize<List<Item>>(r.GetString(4)));
    }
    public void Backup(string path)
    {
        if (Path.GetFullPath(path).Equals(Path.GetFullPath(db.DataSource), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Choisissez un autre fichier.");
        using var dest = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        dest.Open();
        db.BackupDatabase(dest);
    }
    public void Dispose() => db.Dispose();
}
