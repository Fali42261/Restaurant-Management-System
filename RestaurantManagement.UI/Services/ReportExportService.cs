using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;
using RestaurantManagement.UI.ViewModels;

namespace RestaurantManagement.UI.Services;

public static class ReportExportService
{
    public static async Task SharePdfAsync(DashboardViewModel vm)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, BuildFileName(vm, "pdf"));
        await File.WriteAllBytesAsync(path, BuildPdf(vm));
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Share Reports PDF",
            File = new ShareFile(path, "application/pdf")
        });
    }

    public static async Task ShareExcelAsync(DashboardViewModel vm)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, BuildFileName(vm, "xlsx"));
        await File.WriteAllBytesAsync(path, BuildExcel(vm));
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Share Reports Excel",
            File = new ShareFile(path, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
        });
    }

    private static string BuildFileName(DashboardViewModel vm, string extension)
    {
        var range = vm.GetReportDateRange();
        return $"swapDigit-Reports-{range.From:yyyyMMdd}-{range.To:yyyyMMdd}.{extension}";
    }

    private static List<string> BuildReportLines(DashboardViewModel vm)
    {
        var range = vm.GetReportDateRange();
        var lines = new List<string>
        {
            "SWAPDIGIT - BUSINESS REPORT",
            $"Period: {range.From:dd MMM yyyy} to {range.To:dd MMM yyyy}",
            $"Generated: {DateTime.Now:dd MMM yyyy HH:mm}",
            "",
            "BUSINESS SUMMARY",
            $"Paid sales: INR {vm.ReportRevenue:N2}",
            $"Outstanding: INR {vm.ReportOutstanding:N2}",
            $"Tax amount: INR {vm.ReportTaxAmount:N2}",
            $"Discounts: INR {vm.ReportDiscounts:N2}",
            $"Paid bills: {vm.ReportPaidBills}",
            $"Unpaid bills: {vm.ReportUnpaidBills}",
            $"Total orders: {vm.ReportOrderCount}",
            $"Completed orders: {vm.ReportCompletedOrders}",
            $"Open orders: {vm.ReportOpenOrders}",
            $"Cancelled orders: {vm.ReportCancelledOrders}",
            $"Active reservations: {vm.ReportReservations}",
            "",
            "PAYMENT BREAKDOWN"
        };
        lines.AddRange(vm.ReportPayments.Select(p => $"{p.PaymentMethod}: {p.PaymentCount} payments | INR {p.TotalAmount:N2}"));
        if (vm.ReportPayments.Count == 0) lines.Add("No payment records for this period.");
        lines.Add("");
        lines.Add("ORDER STATUS BREAKDOWN");
        lines.AddRange(vm.ReportOrderStatuses.Select(o => $"{o.Status}: {o.OrderCount} orders | INR {o.OrderValue:N2}"));
        if (vm.ReportOrderStatuses.Count == 0) lines.Add("No order records for this period.");
        lines.Add("");
        lines.Add("STAFF PERFORMANCE");
        lines.AddRange(vm.ReportStaffPerformance.Select(s => $"{s.StaffName}: {s.OrderCount} orders, {s.CompletedOrders} completed | INR {s.CompletedSales:N2}"));
        if (vm.ReportStaffPerformance.Count == 0) lines.Add("No staff records for this period.");
        return lines;
    }

    private static byte[] BuildPdf(DashboardViewModel vm)
    {
        const int linesPerPage = 48;
        var lines = BuildReportLines(vm).Select(ToPdfSafeText).ToList();
        var pages = lines.Chunk(linesPerPage).Select(p => p.ToArray()).ToArray();
        if (pages.Length == 0) pages = [Array.Empty<string>()];

        var objects = new List<byte[]>();
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        var pageIds = Enumerable.Range(0, pages.Length).Select(i => 4 + (i * 2)).ToArray();
        objects.Add(Ascii($"<< /Type /Pages /Kids [{string.Join(" ", pageIds.Select(id => $"{id} 0 R"))}] /Count {pages.Length} >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));

        for (var i = 0; i < pages.Length; i++)
        {
            var content = new StringBuilder();
            content.Append("BT /F1 10 Tf 48 790 Td 14 TL\n");
            foreach (var line in pages[i])
            {
                content.Append('(').Append(EscapePdf(line)).Append(") Tj T*\n");
            }
            content.Append("ET");
            var stream = Ascii(content.ToString());
            var pageId = pageIds[i];
            var contentId = pageId + 1;
            objects.Add(Ascii($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentId} 0 R >>"));
            using var streamObject = new MemoryStream();
            var prefix = Ascii($"<< /Length {stream.Length} >>\nstream\n");
            streamObject.Write(prefix);
            streamObject.Write(stream);
            streamObject.Write(Ascii("\nendstream"));
            objects.Add(streamObject.ToArray());
        }

        using var output = new MemoryStream();
        output.Write(Ascii("%PDF-1.4\n%SwapDigit\n"));
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            output.Write(Ascii($"{i + 1} 0 obj\n"));
            output.Write(objects[i]);
            output.Write(Ascii("\nendobj\n"));
        }
        var xrefOffset = output.Position;
        output.Write(Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets.Skip(1))
            output.Write(Ascii($"{offset:0000000000} 00000 n \n"));
        output.Write(Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"));
        return output.ToArray();
    }

    private static byte[] BuildExcel(DashboardViewModel vm)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddXml(archive, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            AddXml(archive, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            AddXml(archive, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Business Report\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            AddXml(archive, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            var sheet = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Optimal);
            using var stream = sheet.Open();
            using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), CloseOutput = false });
            writer.WriteStartDocument(true);
            writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            writer.WriteStartElement("sheetData", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            var row = 0;
            void AddRow(params object?[] values)
            {
                row++;
                writer.WriteStartElement("row", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                writer.WriteAttributeString("r", row.ToString(CultureInfo.InvariantCulture));
                for (var col = 0; col < values.Length; col++)
                {
                    if (values[col] is null) continue;
                    writer.WriteStartElement("c", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    writer.WriteAttributeString("r", $"{ColumnName(col + 1)}{row}");
                    if (values[col] is string text)
                    {
                        writer.WriteAttributeString("t", "inlineStr");
                        writer.WriteStartElement("is", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                        writer.WriteElementString("t", "http://schemas.openxmlformats.org/spreadsheetml/2006/main", text);
                        writer.WriteEndElement();
                    }
                    else
                    {
                        writer.WriteStartElement("v", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                        writer.WriteString(Convert.ToString(values[col], CultureInfo.InvariantCulture) ?? "0");
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }

            var range = vm.GetReportDateRange();
            AddRow("SWAPDIGIT - BUSINESS REPORT");
            AddRow("Period", $"{range.From:dd MMM yyyy} to {range.To:dd MMM yyyy}");
            AddRow("Generated", DateTime.Now.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture));
            AddRow();
            AddRow("BUSINESS SUMMARY");
            AddRow("Metric", "Value");
            AddRow("Paid sales (INR)", vm.ReportRevenue);
            AddRow("Outstanding (INR)", vm.ReportOutstanding);
            AddRow("Tax amount (INR)", vm.ReportTaxAmount);
            AddRow("Discounts (INR)", vm.ReportDiscounts);
            AddRow("Paid bills", vm.ReportPaidBills);
            AddRow("Unpaid bills", vm.ReportUnpaidBills);
            AddRow("Total orders", vm.ReportOrderCount);
            AddRow("Completed orders", vm.ReportCompletedOrders);
            AddRow("Open orders", vm.ReportOpenOrders);
            AddRow("Cancelled orders", vm.ReportCancelledOrders);
            AddRow("Active reservations", vm.ReportReservations);
            AddRow();
            AddRow("PAYMENT BREAKDOWN");
            AddRow("Payment method", "Payment count", "Total amount (INR)");
            foreach (var item in vm.ReportPayments) AddRow(item.PaymentMethod, item.PaymentCount, item.TotalAmount);
            AddRow();
            AddRow("ORDER STATUS BREAKDOWN");
            AddRow("Status", "Order count", "Order value (INR)");
            foreach (var item in vm.ReportOrderStatuses) AddRow(item.Status, item.OrderCount, item.OrderValue);
            AddRow();
            AddRow("STAFF PERFORMANCE");
            AddRow("Staff", "Order count", "Completed orders", "Completed sales (INR)");
            foreach (var item in vm.ReportStaffPerformance) AddRow(item.StaffName, item.OrderCount, item.CompletedOrders, item.CompletedSales);

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }
        return output.ToArray();
    }

    private static void AddXml(ZipArchive archive, string path, string xml)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(xml);
    }

    private static string ColumnName(int column)
    {
        var name = "";
        while (column > 0)
        {
            column--;
            name = (char)('A' + (column % 26)) + name;
            column /= 26;
        }
        return name;
    }

    private static string ToPdfSafeText(string value)
    {
        var safe = new StringBuilder(value.Length);
        foreach (var ch in value)
            safe.Append(ch is >= ' ' and <= '~' ? ch : '?');
        return safe.ToString();
    }

    private static string EscapePdf(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("(", "\\(", StringComparison.Ordinal)
             .Replace(")", "\\)", StringComparison.Ordinal);

    private static byte[] Ascii(string value) => Encoding.ASCII.GetBytes(value);
}
