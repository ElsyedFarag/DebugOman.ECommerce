using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DebugOman.Application.ViewModels.Invoices;
using DebugOman.Domain.Entities;
using DebugOman.Application.ViewModels.Payments;

namespace DebugOman.Infrastructure.Services.Pdf
{
    public static class InvoicePdfDocument
    {
        private static readonly string[] PaymentTableHeaders =
            ["Date", "Method", "Amount (OMR)", "Reference"];

        public static byte[] Generate(
            InvoiceDetailsViewModel invoice,
            IEnumerable<PaymentViewModel> payments,
            decimal remainingAmount)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30, Unit.Point);
                    page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(c => ComposeHeader(c, invoice));

                    page.Content().PaddingVertical(10).Column(col =>
                    {
                        col.Spacing(12);
                        col.Item().Element(c => ComposeInvoiceInfo(c, invoice));
                        col.Item().Element(c => ComposeParties(c, invoice));
                        col.Item().Element(c => ComposeItemsTable(c, invoice));

                        var paymentList = payments.ToList();

                        if (paymentList.Count > 0)
                            col.Item().Element(c =>
                                ComposePayments(c, paymentList, invoice.PaidAmount, remainingAmount));

                        if (!string.IsNullOrWhiteSpace(invoice.Notes))
                            col.Item().Element(c => ComposeNotes(c, invoice.Notes!));
                    });

                    page.Footer().Element(ComposeFooter);
                });
            }).GeneratePdf();
        }

        // ═════════════════════════════════════════════════════
        //  رأس الصفحة
        // ═════════════════════════════════════════════════════
        private static void ComposeHeader(IContainer c, InvoiceDetailsViewModel inv)
        {
            c.BorderBottom(1).BorderColor("#dee2e6").PaddingBottom(10).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("DebugOman").FontSize(22).Bold().FontColor("#212529");
                    col.Item().Text("Your Company Address Here").FontSize(9).FontColor("#6c757d");
                    col.Item().Text("Phone: +968 XXXXXXXX  |  Email: info@debugoman.com")
                               .FontSize(9).FontColor("#6c757d");
                });

                row.ConstantItem(170).Column(col =>
                {
                    col.Item().AlignRight().Text("TAX INVOICE").FontSize(16).Bold().FontColor("#212529");
                    col.Item().AlignRight()
                       .Text($"# {inv.InvoiceNumber}").FontSize(11).FontColor("#495057");

                    col.Item().PaddingTop(5).AlignRight().Element(badge =>
                    {
                        var statusText = inv.Status.ToString() ?? "—";
                        var (bg, fg) = StatusColors(statusText);
                        badge.Background(bg).Padding(4)
                             .Text(statusText).FontSize(9).Bold().FontColor(fg);
                    });
                });
            });
        }

        // ═════════════════════════════════════════════════════
        //  بيانات الفاتورة
        // ═════════════════════════════════════════════════════
        private static void ComposeInvoiceInfo(IContainer c, InvoiceDetailsViewModel inv)
        {
            c.Background("#f8f9fa").Padding(10).Column(col =>
            {
                col.Spacing(5);
                InfoRow(col, "Invoice Date:", inv.InvoiceDate.ToString("dd MMMM yyyy, HH:mm"));

                if (inv.PaidAt.HasValue)
                    InfoRow(col, "Paid Date:", inv.PaidAt.Value.ToString("dd MMMM yyyy, HH:mm"));

                // ✅ FIX: PaymentStatus?.ToString() بدل PaymentStatus.ToString()
                InfoRow(col, "Payment Status:", inv.PaymentStatus.ToString() ?? "—");
            });
        }

        // ═════════════════════════════════════════════════════
        //  العميل والكاشير
        // ═════════════════════════════════════════════════════
        private static void ComposeParties(IContainer c, InvoiceDetailsViewModel inv)
        {
            c.Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("Bill To:").Bold();
                    col.Item().PaddingTop(4).Column(inner =>
                    {
                        inner.Spacing(2);
                        if (inv.Customer != null)
                        {
                            inner.Item().Text(inv.Customer.FullName);
                            inner.Item().Text(inv.Customer.Email ?? "").FontSize(9).FontColor("#6c757d");
                            inner.Item().Text(inv.Customer.PhoneNumber ?? "").FontSize(9).FontColor("#6c757d");
                        }
                        else
                        {
                            inner.Item().Text("Walk-in Customer").Italic().FontColor("#6c757d");
                        }
                    });
                });

                row.RelativeItem().AlignRight().Column(col =>
                {
                    col.Item().Text("Cashier:").Bold();
                    col.Item().PaddingTop(4)
                       .Text(inv.Cashier?.FullName ?? "Not assigned").FontColor("#495057");
                });
            });
        }

        // ═════════════════════════════════════════════════════
        //  جدول المنتجات
        // ═════════════════════════════════════════════════════
        private static void ComposeItemsTable(IContainer c, InvoiceDetailsViewModel inv)
        {
            c.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(26);
                    cols.RelativeColumn(4);
                    cols.RelativeColumn(1);
                    cols.RelativeColumn(1.6f);
                    cols.RelativeColumn(1.6f);
                });

                // ✅ FIX: HeaderCell يستقبل IContainer (من table.Header callback)
                //         وليس HeaderDescriptor الذي لا يوجد في QuestPDF
                table.Header(header =>
                {
                    TableHeaderCell(header.Cell(), "#", alignRight: false);
                    TableHeaderCell(header.Cell(), "Description", alignRight: false);
                    TableHeaderCell(header.Cell(), "Qty", alignRight: true);
                    TableHeaderCell(header.Cell(), "Unit Price (OMR)", alignRight: true);
                    TableHeaderCell(header.Cell(), "Total (OMR)", alignRight: true);
                });

                if (inv.InvoiceItems != null)
                {
                    int n = 1;
                    bool odd = true;
                    foreach (var item in inv.InvoiceItems)
                    {
                        string bg = odd ? Colors.White : "#f8f9fa";
                        odd = !odd;

                        BodyCell(table, n++.ToString(), bg, alignRight: false);
                        BodyCell(table, item.ProductNameSnapshot ?? "—", bg, alignRight: false);
                        BodyCell(table, item.Quantity.ToString(), bg, alignRight: true);
                        BodyCell(table, item.UnitPrice.ToString("F3"), bg, alignRight: true);
                        BodyCell(table, item.TotalPrice.ToString("F3"), bg, alignRight: true);
                    }
                }

                SummaryRow(table, "Subtotal:", $"{inv.SubTotal:F3} OMR", "#f8f9fa", "#212529", bold: false);

                if (inv.Discount > 0)
                    SummaryRow(table, "Discount:", $"-{inv.Discount:F3} OMR", "#fff5f5", "#dc3545", bold: false);

                if (inv.Tax > 0)
                    SummaryRow(table, "Tax:", $"+{inv.Tax:F3} OMR", "#f8f9fa", "#212529", bold: false);

                if (inv.ShippingCost > 0)
                    SummaryRow(table, "Shipping:", $"+{inv.ShippingCost:F3} OMR", "#f8f9fa", "#212529", bold: false);

                // ── TOTAL ────────────────────────────────────
                table.Cell().ColumnSpan(4).Background("#343a40").Padding(8).AlignRight()
                     .Text("TOTAL:").Bold().FontSize(12).FontColor(Colors.White);
                table.Cell().Background("#343a40").Padding(8).AlignRight()
                     .Text($"{inv.TotalAmount:F3} OMR").Bold().FontSize(12).FontColor(Colors.White);
            });
        }

        // ═════════════════════════════════════════════════════
        //  سجل المدفوعات
        // ═════════════════════════════════════════════════════
        private static void ComposePayments(
            IContainer c,
            List<PaymentViewModel> payments,
            decimal paidAmount,
            decimal remaining)
        {
            c.Column(col =>
            {
                col.Item().Text("Payment History:").Bold();
                col.Item().PaddingTop(6).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(1.5f);
                        cols.RelativeColumn(1.5f);
                        cols.RelativeColumn(2);
                    });

                    // ✅ FIX: نفس الأسلوب — header.Cell() يُعيد IContainer
                    table.Header(header =>
                    {
                        foreach (var title in PaymentTableHeaders)
                            TableHeaderCell(header.Cell(), title, alignRight: false);
                    });

                    bool odd = true;
                    foreach (var p in payments)
                    {
                        string bg = odd ? Colors.White : "#f8f9fa";
                        odd = !odd;

                        BodyCell(table, p.PaymentDate.ToString("dd MMM yyyy HH:mm"), bg, false);
                        BodyCell(table, p.PaymentMethodName ?? "—", bg, false);
                        BodyCell(table, p.Amount.ToString("F3"), bg, true);
                        BodyCell(table, p.ReferenceNumber ?? "—", bg, false);
                    }

                    // إجمالي المدفوع
                    table.Cell().ColumnSpan(2).Background("#d1ecf1").Padding(6)
                         .Text("Total Paid:").Bold().FontSize(9);
                    table.Cell().Background("#d1ecf1").Padding(6).AlignRight()
                         .Text($"{paidAmount:F3} OMR").Bold().FontSize(9);
                    table.Cell().Background("#d1ecf1").Padding(6).Text("");

                    // المتبقي
                    string remBg = remaining > 0 ? "#f8d7da" : "#d4edda";
                    string remFg = remaining > 0 ? "#721c24" : "#155724";

                    table.Cell().ColumnSpan(2).Background(remBg).Padding(6)
                         .Text("Remaining:").Bold().FontSize(9);
                    table.Cell().Background(remBg).Padding(6).AlignRight()
                         .Text($"{remaining:F3} OMR").Bold().FontSize(9).FontColor(remFg);
                    table.Cell().Background(remBg).Padding(6).Text("");
                });
            });
        }

        // ═════════════════════════════════════════════════════
        //  الملاحظات
        // ═════════════════════════════════════════════════════
        private static void ComposeNotes(IContainer c, string notes)
        {
            c.Column(col =>
            {
                col.Item().Text("Notes:").Bold();
                col.Item().PaddingTop(4)
                   .Text(notes).FontSize(9).Italic().FontColor("#6c757d");
            });
        }

        // ═════════════════════════════════════════════════════
        //  تذييل الصفحة
        // ═════════════════════════════════════════════════════
        private static void ComposeFooter(IContainer c)
        {
            c.BorderTop(1).BorderColor("#dee2e6").PaddingTop(8).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Spacing(2);
                    col.Item().Text("Thank you for your business!")
                               .FontSize(9).Bold().FontColor("#495057");
                    col.Item().Text("This is a computer-generated invoice and does not require a signature.")
                               .FontSize(8).FontColor("#6c757d");
                    col.Item().Text("For any inquiries, please contact our customer service.")
                               .FontSize(8).FontColor("#6c757d");
                });

                row.ConstantItem(80).AlignRight().AlignBottom().Text(text =>
                {
                    text.Span("Page ").FontSize(8).FontColor("#adb5bd");
                    text.CurrentPageNumber().FontSize(8).FontColor("#adb5bd");
                    text.Span(" / ").FontSize(8).FontColor("#adb5bd");
                    text.TotalPages().FontSize(8).FontColor("#adb5bd");
                });
            });
        }

        // ═════════════════════════════════════════════════════
        //  Helpers
        // ═════════════════════════════════════════════════════

        private static void InfoRow(ColumnDescriptor col, string label, string value)
        {
            col.Item().Row(row =>
            {
                row.ConstantItem(110).Text(label).Bold().FontSize(9).FontColor("#495057");
                row.RelativeItem().Text(value).FontSize(9);
            });
        }

        // ✅ FIX: يستقبل IContainer (ناتج header.Cell()) وليس HeaderDescriptor
        private static void TableHeaderCell(IContainer cell, string text, bool alignRight)
        {
            var styled = cell.Background("#e9ecef").Padding(6);
            if (alignRight)
                styled.AlignRight().Text(text).Bold().FontSize(9);
            else
                styled.Text(text).Bold().FontSize(9);
        }

        private static void BodyCell(TableDescriptor table, string text, string bg, bool alignRight)
        {
            var cell = table.Cell().Background(bg)
                            .BorderBottom(1).BorderColor("#dee2e6").Padding(5);
            if (alignRight)
                cell.AlignRight().Text(text).FontSize(9);
            else
                cell.Text(text).FontSize(9);
        }

        private static void SummaryRow(
            TableDescriptor table,
            string label, string value,
            string bg, string fg,
            bool bold)
        {
            var lc = table.Cell().ColumnSpan(4).Background(bg).Padding(5)
                          .AlignRight().Text(label).FontSize(9).FontColor(fg);
            if (bold) lc.Bold();

            var vc = table.Cell().Background(bg).Padding(5)
                          .AlignRight().Text(value).FontSize(9).FontColor(fg);
            if (bold) vc.Bold();
        }

        private static (string bg, string fg) StatusColors(string? status) => status switch
        {
            "Paid" => ("#d4edda", "#155724"),
            "Unpaid" => ("#f8d7da", "#721c24"),
            "PartiallyPaid" => ("#fff3cd", "#856404"),
            "Cancelled" => ("#e2e3e5", "#383d41"),
            _ => ("#e2e3e5", "#383d41")
        };
    }
}