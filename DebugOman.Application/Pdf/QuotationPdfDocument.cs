using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Pdf
{
    public static class QuotationPdfDocument
    {
        private static readonly string[] ItemHeaders =
            ["#", "SKU", "Description", "Qty", "Unit Price (OMR)", "Discount", "Total (OMR)"];

        // ─────────────────────────────────────────────────────
        //  نقطة الدخول
        // ─────────────────────────────────────────────────────
        public static byte[] Generate(Quotation quotation)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30, Unit.Point);
                    page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(c => ComposeHeader(c, quotation));

                    page.Content().PaddingVertical(10).Column(col =>
                    {
                        col.Spacing(12);
                        col.Item().Element(c => ComposeQuotationInfo(c, quotation));
                        col.Item().Element(c => ComposeParties(c, quotation));
                        col.Item().Element(c => ComposeItemsTable(c, quotation));

                        if (!string.IsNullOrWhiteSpace(quotation.Notes))
                            col.Item().Element(c => ComposeTextBlock(c, "Notes:", quotation.Notes!));

                        if (!string.IsNullOrWhiteSpace(quotation.TermsAndConditions))
                            col.Item().Element(c => ComposeTextBlock(c, "Terms & Conditions:", quotation.TermsAndConditions!));
                    });

                    page.Footer().Element(ComposeFooter);
                });
            }).GeneratePdf();
        }

        // ═════════════════════════════════════════════════════
        //  رأس الصفحة
        // ═════════════════════════════════════════════════════
        private static void ComposeHeader(IContainer c, Quotation q)
        {
            c.BorderBottom(1).BorderColor("#dee2e6").PaddingBottom(10).Row(row =>
            {
                // يسار: معلومات الشركة
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("DebugOman").FontSize(22).Bold().FontColor("#212529");
                    col.Item().Text("Your Company Address Here").FontSize(9).FontColor("#6c757d");
                    col.Item().Text("Phone: +968 XXXXXXXX  |  Email: info@debugoman.com")
                               .FontSize(9).FontColor("#6c757d");
                });

                // يمين: رقم العرض والحالة
                row.ConstantItem(170).Column(col =>
                {
                    col.Item().AlignRight()
                       .Text("QUOTATION").FontSize(16).Bold().FontColor("#212529");
                    col.Item().AlignRight()
                       .Text($"# {q.QuotationNumber}").FontSize(11).FontColor("#495057");
                    col.Item().PaddingTop(5).AlignRight().Element(badge =>
                    {
                        var (bg, fg) = StatusColors(q.Status.ToString());
                        badge.Background(bg).Padding(4)
                             .Text(q.Status.ToString()).FontSize(9).Bold().FontColor(fg);
                    });
                });
            });
        }

        // ═════════════════════════════════════════════════════
        //  بيانات العرض (التواريخ، الصلاحية، الحالة)
        // ═════════════════════════════════════════════════════
        private static void ComposeQuotationInfo(IContainer c, Quotation q)
        {
            var daysLeft = q.GetDaysLeft();
            var validityText = q.GetValidityStatus();
            var (vBg, vFg) = ValidityColors(validityText);

            c.Background("#f8f9fa").Padding(10).Column(col =>
            {
                col.Spacing(5);
                InfoRow(col, "Quotation Date:", q.QuotationDate.ToString("dd MMMM yyyy, HH:mm"));
                InfoRow(col, "Valid Until:", q.ValidUntil.ToString("dd MMMM yyyy"));

                // شارة الصلاحية
                col.Item().Row(row =>
                {
                    row.ConstantItem(110).Text("Validity:").Bold().FontSize(9).FontColor("#495057");
                    row.AutoItem().Background(vBg).Padding(3)
                       .Text($"{validityText}{(daysLeft > 0 ? $"  ({daysLeft} days left)" : "")}")
                       .FontSize(9).Bold().FontColor(vFg);
                });

                if (q.SpecialDiscountPercentage > 0)
                    InfoRow(col, "Special Discount:",
                        $"{q.SpecialDiscountPercentage:F2}%" +
                        (string.IsNullOrWhiteSpace(q.SpecialDiscountReason) ? "" : $"  — {q.SpecialDiscountReason}"));

                if (q.FollowUpDate.HasValue)
                    InfoRow(col, "Follow-up Date:", q.FollowUpDate.Value.ToString("dd MMMM yyyy"));
            });
        }

        // ═════════════════════════════════════════════════════
        //  العميل والموظف المنشئ
        // ═════════════════════════════════════════════════════
        private static void ComposeParties(IContainer c, Quotation q)
        {
            c.Row(row =>
            {
                // Bill To
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text("Prepared For:").Bold();
                    col.Item().PaddingTop(4).Column(inner =>
                    {
                        inner.Spacing(2);
                        if (q.Customer != null)
                        {
                            inner.Item().Text(q.Customer.FullName);
                            inner.Item().Text(q.Customer.Email ?? "").FontSize(9).FontColor("#6c757d");
                            inner.Item().Text(q.Customer.PhoneNumber ?? "").FontSize(9).FontColor("#6c757d");
                        }
                        else
                        {
                            inner.Item().Text("Walk-in Customer").Italic().FontColor("#6c757d");
                        }
                    });
                });

                // Prepared By
                row.RelativeItem().AlignRight().Column(col =>
                {
                    col.Item().Text("Prepared By:").Bold();
                    col.Item().PaddingTop(4).Column(inner =>
                    {
                        inner.Spacing(2);
                        if (q.CreatedByEmployee != null)
                        {
                            inner.Item().Text($"{q.CreatedByEmployee.FirstName} {q.CreatedByEmployee.LastName}")
                                        .FontColor("#495057");
                            inner.Item().Text(q.CreatedByEmployee.Position ?? "")
                                        .FontSize(9).FontColor("#6c757d");
                            inner.Item().Text(q.CreatedByEmployee.Email ?? "")
                                        .FontSize(9).FontColor("#6c757d");
                        }
                        else
                        {
                            inner.Item().Text("—").FontColor("#6c757d");
                        }
                    });
                });
            });
        }

        // ═════════════════════════════════════════════════════
        //  جدول البنود
        // ═════════════════════════════════════════════════════
        private static void ComposeItemsTable(IContainer c, Quotation q)
        {
            c.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(24);    // #
                    cols.RelativeColumn(1.2f);  // SKU
                    cols.RelativeColumn(3.5f);  // الوصف
                    cols.RelativeColumn(0.7f);  // الكمية
                    cols.RelativeColumn(1.4f);  // سعر الوحدة
                    cols.RelativeColumn(1.2f);  // الخصم
                    cols.RelativeColumn(1.4f);  // الإجمالي
                });

                // ── رأس الجدول ──
                table.Header(header =>
                {
                    bool[] rightAlign = [false, false, false, true, true, true, true];
                    for (int i = 0; i < ItemHeaders.Length; i++)
                        TableHeaderCell(header.Cell(), ItemHeaders[i], rightAlign[i]);
                });

                // ── الصفوف ──
                if (q.QuotationItems?.Count > 0)
                {
                    int n = 1;
                    bool odd = true;
                    foreach (var item in q.QuotationItems)
                    {
                        string bg = odd ? Colors.White : "#f8f9fa"; odd = !odd;
                        string name = item.GetDisplayName();
                        string sku = item.GetDisplaySku();
                        decimal finalTotal = item.GetFinalPrice();

                        // خصم السطر
                        string discountText = "—";
                        if (item.LineDiscountPercentage > 0)
                            discountText = $"{item.LineDiscountPercentage:F1}%";
                        else if (item.LineDiscountAmount > 0)
                            discountText = $"-{item.LineDiscountAmount:F3}";

                        // السعر المعروض
                        string unitPriceText = item.SpecialPrice.HasValue && item.SpecialPrice.Value > 0
                            ? $"{item.SpecialPrice.Value:F3} *"
                            : item.UnitPrice.ToString("F3");

                        BodyCell(table, n++.ToString(), bg, false);
                        BodyCell(table, sku, bg, false);

                        // الوصف — مع ملاحظة المنتج إن وُجدت
                        var descCell = table.Cell().Background(bg)
                                            .BorderBottom(1).BorderColor("#dee2e6").Padding(5);
                        if (!string.IsNullOrWhiteSpace(item.Notes))
                        {
                            descCell.Column(inner =>
                            {
                                inner.Item().Text(name).FontSize(9);
                                inner.Item().Text(item.Notes).FontSize(8).Italic().FontColor("#6c757d");
                            });
                        }
                        else
                        {
                            descCell.Text(name).FontSize(9);
                        }

                        BodyCell(table, item.Quantity.ToString(), bg, true);
                        BodyCell(table, unitPriceText, bg, true);
                        BodyCell(table, discountText, bg, true);
                        BodyCell(table, finalTotal.ToString("F3"), bg, true);
                    }
                }

                // ── ملاحظة السعر الخاص ──
                bool hasSpecialPrice = q.QuotationItems?.Any(i =>
                    i.SpecialPrice.HasValue && i.SpecialPrice.Value > 0) ?? false;

                if (hasSpecialPrice)
                {
                    table.Cell().ColumnSpan(7).Background("#fff9e6").Padding(5)
                         .Text("* Special price applied").FontSize(8).Italic().FontColor("#856404");
                }

                // ── الإجماليات ──
                SummaryRow(table, "Subtotal:", $"{q.SubTotal:F3} OMR", "#f8f9fa", "#212529", bold: false);

                if (q.Discount > 0)
                    SummaryRow(table, "Discount:", $"-{q.Discount:F3} OMR", "#fff5f5", "#dc3545", bold: false);

                if (q.SpecialDiscountPercentage > 0)
                {
                    var specDiscount = q.TotalAmount * q.SpecialDiscountPercentage / 100;
                    SummaryRow(table,
                        $"Special Discount ({q.SpecialDiscountPercentage:F1}%):",
                        $"-{specDiscount:F3} OMR",
                        "#fff9e6", "#856404", bold: false);
                }

                if (q.Tax > 0)
                    SummaryRow(table, "Tax:", $"+{q.Tax:F3} OMR", "#f8f9fa", "#212529", bold: false);

                if (q.ShippingCost > 0)
                    SummaryRow(table, "Shipping:", $"+{q.ShippingCost:F3} OMR", "#f8f9fa", "#212529", bold: false);

                // ── TOTAL ──
                table.Cell().ColumnSpan(6).Background("#343a40").Padding(8).AlignRight()
                     .Text("TOTAL:").Bold().FontSize(12).FontColor(Colors.White);
                table.Cell().Background("#343a40").Padding(8).AlignRight()
                     .Text($"{q.GetDiscountedTotal():F3} OMR").Bold().FontSize(12).FontColor(Colors.White);
            });
        }

        // ═════════════════════════════════════════════════════
        //  ملاحظات / شروط وأحكام
        // ═════════════════════════════════════════════════════
        private static void ComposeTextBlock(IContainer c, string title, string content)
        {
            c.Column(col =>
            {
                col.Item().Text(title).Bold();
                col.Item().PaddingTop(4)
                   .Text(content).FontSize(9).FontColor("#495057");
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
                    col.Item().Text("This is a computer-generated quotation.")
                               .FontSize(9).Bold().FontColor("#495057");
                    col.Item().Text("Prices are subject to change after the validity date.")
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
                row.ConstantItem(120).Text(label).Bold().FontSize(9).FontColor("#495057");
                row.RelativeItem().Text(value).FontSize(9);
            });
        }

        private static void TableHeaderCell(IContainer cell, string text, bool alignRight)
        {
            var styled = cell.Background("#e9ecef").Padding(6);
            if (alignRight) styled.AlignRight().Text(text).Bold().FontSize(9);
            else styled.Text(text).Bold().FontSize(9);
        }

        private static void BodyCell(TableDescriptor table, string text, string bg, bool alignRight)
        {
            var cell = table.Cell().Background(bg)
                            .BorderBottom(1).BorderColor("#dee2e6").Padding(5);
            if (alignRight) cell.AlignRight().Text(text).FontSize(9);
            else cell.Text(text).FontSize(9);
        }

        private static void SummaryRow(
            TableDescriptor table,
            string label, string value,
            string bg, string fg, bool bold)
        {
            var lc = table.Cell().ColumnSpan(6).Background(bg).Padding(5)
                          .AlignRight().Text(label).FontSize(9).FontColor(fg);
            if (bold) lc.Bold();

            var vc = table.Cell().Background(bg).Padding(5)
                          .AlignRight().Text(value).FontSize(9).FontColor(fg);
            if (bold) vc.Bold();
        }

        private static (string bg, string fg) StatusColors(string? status) => status switch
        {
            "Draft" => ("#e2e3e5", "#383d41"),
            "Sent" => ("#cce5ff", "#004085"),
            "Approved" => ("#d4edda", "#155724"),
            "Accepted" => ("#d4edda", "#155724"),
            "Rejected" => ("#f8d7da", "#721c24"),
            "Cancelled" => ("#e2e3e5", "#383d41"),
            "Expired" => ("#fff3cd", "#856404"),
            _ => ("#e2e3e5", "#383d41")
        };

        private static (string bg, string fg) ValidityColors(string? status) => status switch
        {
            "Valid" => ("#d4edda", "#155724"),
            "Expiring Soon" => ("#fff3cd", "#856404"),
            "Expired" => ("#f8d7da", "#721c24"),
            _ => ("#e2e3e5", "#383d41")
        };
    }
}