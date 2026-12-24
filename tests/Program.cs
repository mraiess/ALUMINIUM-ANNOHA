var dir = Directory.CreateTempSubdirectory();
try
{
    using var db = new Store(Path.Combine(dir.FullName, "a.db"));
    void Check(bool ok) { if (!ok) throw new Exception("Test failed"); }
    Product p = new(0, "abc", "Profilé", "Aluminium", 5, 10.01m);
    db.Save(p);
    try { db.Save(p with { Reference = "ABC" }); Check(false); } catch (ArgumentException) { }
    p = db.Products().Single();
    Check(p.Reference == "ABC" && p.Sell == 10.01m);
    var line = new Item(p.Reference, p.Name, Store.Parse("1,5", true), p.Sell);
    Check(line.Amount == 15.02m);
    var s = db.Save(new Sale(0, "BL", "24/12/2026", "Client", Enumerable.Repeat(line, 100).ToList()));
    Check(s.Total == 1502 && s.Id == 1);
    db.Save(p with { Sell = 22 });
    Check(db.Products().Single().Sell == 22);
    db.Delete(p.Id);
    db.Save(s with { Client = "Test" });
    Check(db.Save(s with { Id = 0, Type = "FA" }).Id == 2);
    var backup = Path.Combine(dir.FullName, "b.db");
    db.Backup(backup);
    using var copy = new Store(backup);
    Check(copy.Products().Count == 0 && copy.History().Last().Client == "Test" && copy.History().Last().Total == 1502);
    Console.WriteLine("OK");
}
finally { dir.Delete(true); }
