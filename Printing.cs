using System.Drawing.Printing;

static class Printing
{
    public static void Run(Sale sale, bool pdf)
    {
        using var doc = new PrintDocument { DocumentName = sale.Number };
        if (pdf)
        {
            doc.PrinterSettings.PrinterName = "Microsoft Print to PDF";
            if (!doc.PrinterSettings.IsValid)
                throw new InvalidOperationException("Activez Microsoft Print to PDF dans les fonctionnalités de Windows.");
            using var file = new SaveFileDialog { FileName = sale.Number + ".pdf", Filter = "Document PDF|*.pdf" };
            if (file.ShowDialog() != DialogResult.OK) return;
            doc.PrinterSettings.PrintToFile = true;
            doc.PrinterSettings.PrintFileName = file.FileName;
            doc.PrintController = new StandardPrintController();
        }
        else
        {
            using var dialog = new PrintDialog { Document = doc, UseEXDialog = true };
            if (dialog.ShowDialog() != DialogResult.OK) return;
        }
        var a4 = doc.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(x => x.Kind == PaperKind.A4);
        if (a4 != null) doc.DefaultPageSettings.PaperSize = a4;
        doc.DefaultPageSettings.Landscape = false;
        doc.DefaultPageSettings.Margins = new Margins(52, 52, 55, 55);
        using var title = new Font("Segoe UI", 18, FontStyle.Bold);
        using var heading = new Font("Segoe UI", 12, FontStyle.Bold);
        using var regular = new Font("Segoe UI", 10);
        using var small = new Font("Segoe UI", 9);
        using var ink = new SolidBrush(Color.FromArgb(22, 43, 66));
        using var accent = new SolidBrush(Color.FromArgb(0, 115, 106));
        int index = 0, page = 0;
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics;
            var b = e.MarginBounds;
            if (b.Height < 560 || b.Width < 480) throw new InvalidOperationException("Sélectionnez le format A4.");
            g.TranslateTransform(b.Left - e.PageSettings.HardMarginX, b.Top - e.PageSettings.HardMarginY);
            float w = b.Width;
            void Text(string s, Font f, float x, float y, float width, float height, bool right = false, Brush brush = null)
            {
                using var fmt = new StringFormat { Alignment = right ? StringAlignment.Far : StringAlignment.Near, LineAlignment = StringAlignment.Center };
                if (g.MeasureString(s, f, (int)width).Height > height && f.Size > 6)
                {
                    using var smaller = new Font(f.FontFamily, f.Size - 1, f.Style);
                    Text(s, smaller, x, y, width, height, right, brush);
                    return;
                }
                g.DrawString(s, f, brush ?? ink, new RectangleF(x, y, width, height), fmt);
            }
            Text("ALUMINIUM ANNOHA", title, 0, 0, w, 42);
            g.FillRectangle(accent, 0, 49, w, 3);
            Text(sale.Type == "BL" ? "BON DE LIVRAISON" : "FACTURE", heading, 0, 68, w * .6f, 32);
            Text(sale.Number, heading, w * .6f, 68, w * .4f, 32, true);
            Text("Client  •  " + sale.Client, regular, 0, 102, w * .7f, 54);
            Text(sale.Date, regular, w * .7f, 102, w * .3f, 54, true);
            float[] cuts = [0, .17f, .52f, .64f, .80f, 1];
            void Row(string[] values, int y, int h, bool header = false)
            {
                for (int i = 0; i < 5; i++)
                    Text(values[i], header ? small : regular, w * cuts[i] + 4, y, w * (cuts[i + 1] - cuts[i]) - 8, h, i >= 2, header ? Brushes.White : ink);
            }
            g.FillRectangle(ink, 0, 168, w, 34);
            Row(["Référence", "Désignation", "Quantité", "P.U. MAD", "Montant MAD"], 168, 34, true);
            int y = 202;
            while (index < sale.Items.Count && y + 64 <= b.Height - 130)
            {
                var i = sale.Items[index++];
                Row([i.Reference, i.Name, i.Qty.ToString("0.###"), i.Price.ToString("N2"), i.Amount.ToString("N2")], y, 64);
                y += 64; g.DrawLine(Pens.LightGray, 0, y, w, y);
            }
            e.HasMorePages = index < sale.Items.Count;
            if (!e.HasMorePages)
            {
                Text($"TOTAL   {sale.Total:N2} MAD", heading, 0, y + 8, w, 40, true, accent);
                Text("Signature du client", small, 0, y + 50, w, 24);
            }
            Text($"{sale.Number}    •    Page {++page}", small, 0, b.Height - 26, w, 26, true);
        };
        doc.Print();
    }
}
