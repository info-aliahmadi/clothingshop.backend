using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace Hydra.Kernel.Extension
{
    /// <summary>
    /// Extension method for converting GridReportData to PDF using QuestPDF
    /// </summary>
    public static class GridReportPdfExtension
    {
        /// <summary>
        /// Converts GridReportData to PDF byte array
        /// </summary>
        /// <param name="gridReportData">The grid report data to convert</param>
        /// <param name="reportTitle">Report title (displayed in header center)</param>
        /// <param name="logoPath">Optional logo path (displayed in header right)</param>
        /// <returns>PDF as byte array</returns>
        public static byte[] ToPdf(this GridReportData gridReportData, string reportTitle = "گزارش", string? logoPath = null)
        {
            try
            {
                if (gridReportData == null)
                    throw new ArgumentNullException(nameof(gridReportData));

                QuestPDF.Settings.License = LicenseType.Community;

                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(2, Unit.Centimetre);
                        page.PageColor(Colors.White);
                        page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Vazir"));

                        // Header
                        page.Header().Element(header =>
                        {
                            header.Column(column =>
                            {
                                column.Item().Row(row =>
                                {
                                    // Left: Report Date
                                    row.RelativeItem().Text($"تاریخ گزارش: {DateTime.Now.ToString("yyyy/MM/dd HH:mm", CultureInfo.CreateSpecificCulture("fa-IR"))}")
                                        .AlignRight()
                                        .FontSize(9)
                                        .FontColor(Colors.Grey.Darken2);

                                    // Center: Report Title
                                    row.RelativeItem(2).Text(reportTitle)
                                        .AlignCenter()
                                        .FontSize(16)
                                        .Bold()
                                        .FontColor(Colors.Blue.Darken3);

                                    // Right: Logo (if provided)
                                    row.RelativeItem().Element(logoContainer =>
                                    {
                                        if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
                                        {
                                            logoContainer.AlignRight().Width(60).Height(60).Image(logoPath);
                                        }
                                    });
                                });

                                // Header separator line
                                column.Item().PaddingTop(10).PaddingBottom(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                            });
                        });

                        // Content
                        page.Content()
                            .Table(table =>
                            {
                                // Define columns based on gridReportData
                                var columnCount = gridReportData.Columns?.Count ?? 0;

                                if (columnCount == 0)
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn();
                                    });

                                    table.Cell().ColumnSpan(1).Padding(20).Text("داده‌ای برای نمایش وجود ندارد")
                                        .AlignCenter()
                                        .FontSize(12)
                                        .FontColor(Colors.Grey.Medium);
                                }
                                else
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        for (int i = 0; i < columnCount; i++)
                                        {
                                            columns.RelativeColumn();
                                        }
                                    });

                                    // Header row
                                    table.Header(header =>
                                    {
                                        foreach (var columnInfo in gridReportData.Columns)
                                        {
                                            header.Cell()
                                                .Background(Colors.Blue.Darken3)
                                                .BorderBottom(2)
                                                .Padding(8)
                                                .AlignCenter()
                                                .AlignMiddle()
                                                .Text(columnInfo.Header)
                                                .FontSize(10)
                                                .Bold()
                                                .FontColor(Colors.White);
                                        }
                                    });

                                    // Data rows
                                    if (gridReportData.Rows != null && gridReportData.Rows.Any())
                                    {
                                        var rowIndex = 0;
                                        foreach (var row in gridReportData.Rows)
                                        {
                                            foreach (var columnInfo in gridReportData.Columns)
                                            {
                                                var value = row.ContainsKey(columnInfo.Column) ? row[columnInfo.Column] : null;
                                                var displayValue = FormatValue(value);

                                                // Alternate row colors
                                                if (rowIndex % 2 == 0)
                                                {
                                                    table.Cell()
                                                        .Background(Colors.Grey.Lighten5)
                                                        .BorderBottom(0.5f)
                                                        .BorderColor(Colors.Grey.Lighten2)
                                                        .Padding(6)
                                                        .AlignMiddle()
                                                        .Text(displayValue)
                                                        .FontSize(9)
                                                        .FontColor(Colors.Grey.Darken3)
                                                        .AlignRight();
                                                }
                                                else
                                                {
                                                    table.Cell()
                                                        .BorderBottom(0.5f)
                                                        .BorderColor(Colors.Grey.Lighten2)
                                                        .Padding(6)
                                                        .AlignMiddle()
                                                        .Text(displayValue)
                                                        .FontSize(9)
                                                        .FontColor(Colors.Grey.Darken3)
                                                        .AlignRight();
                                                }
                                            }
                                            rowIndex++;
                                        }
                                    }
                                    else
                                    {
                                        // Empty state
                                        table.Cell().ColumnSpan((uint)columnCount).Padding(20).Text("داده‌ای برای نمایش وجود ندارد")
                                            .AlignCenter()
                                            .FontSize(11)
                                            .FontColor(Colors.Grey.Medium);
                                    }
                                }
                            });

                        // Footer
                        page.Footer().Element(footer =>
                        {
                            footer.Column(column =>
                            {
                                // Footer separator line
                                column.Item().PaddingTop(5).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                                column.Item().AlignCenter().Text(text =>
                                {
                                    text.Span("صفحه ").FontSize(9).FontColor(Colors.Grey.Medium);
                                    text.CurrentPageNumber().FontSize(9).FontColor(Colors.Grey.Medium);
                                    text.Span(" از ").FontSize(9).FontColor(Colors.Grey.Medium);
                                    text.TotalPages().FontSize(9).FontColor(Colors.Grey.Medium);
                                });
                            });
                        });
                    });
                });

                return document.GeneratePdf();
            }
            catch (Exception ex)
            {

                throw;
            }

        }

        /// <summary>
        /// Formats a value for display in PDF
        /// </summary>
        private static string FormatValue(object? value)
        {
            if (value == null || value == DBNull.Value)
                return "-";

            if (value is DateTime dateTime)
            {
                return dateTime.ToString("yyyy/MM/dd HH:mm", CultureInfo.CreateSpecificCulture("fa-IR"));
            }

            if (value is decimal || value is double || value is float)
            {
                return string.Format(CultureInfo.CreateSpecificCulture("fa-IR"), "{0:N2}", value);
            }

            if (value is bool boolValue)
            {
                return boolValue ? "بله" : "خیر";
            }

            return value.ToString() ?? "-";
        }

        /// <summary>
        /// Saves GridReportData as PDF file
        /// </summary>
        /// <param name="gridReportData">The grid report data to convert</param>
        /// <param name="filePath">Path where to save the PDF file</param>
        /// <param name="reportTitle">Report title (displayed in header center)</param>
        /// <param name="logoPath">Optional logo path (displayed in header right)</param>
        public static void SaveAsPdf(this GridReportData gridReportData, string filePath, string reportTitle = "گزارش", string? logoPath = null)
        {
            var pdfBytes = gridReportData.ToPdf(reportTitle, logoPath);
            File.WriteAllBytes(filePath, pdfBytes);
        }

        /// <summary>
        /// Converts GridReportData to PDF stream
        /// </summary>
        /// <param name="gridReportData">The grid report data to convert</param>
        /// <param name="reportTitle">Report title (displayed in header center)</param>
        /// <param name="logoPath">Optional logo path (displayed in header right)</param>
        /// <returns>PDF as MemoryStream</returns>
        public static MemoryStream ToPdfStream(this GridReportData gridReportData, string reportTitle = "گزارش", string? logoPath = null)
        {
            var pdfBytes = gridReportData.ToPdf(reportTitle, logoPath);
            return new MemoryStream(pdfBytes);
        }


        public static byte[] GenerateThermalLabels(
            string title,
            byte[] imageBytes,
            int quantity,
            int columns = 2,
            int printerWidthMm = 80,
            float barcodeHeightMm = 18f,
            float spacingMm = 4f)
        {
            try
            {
                if (imageBytes == null || imageBytes.Length == 0)
                    throw new FileNotFoundException("Barcode image not found.");

                if (quantity <= 0)
                    throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

                QuestPDF.Settings.License = LicenseType.Community;

                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        // عرض رول 80mm
                        page.ContinuousSize(printerWidthMm, Unit.Millimetre); // بهترین گزینه برای لیبل
                        page.Margin(4, Unit.Millimetre);
                        page.PageColor(Colors.White);

                        page.Content().Column(column =>
                        {
                            column.Spacing(spacingMm);

                            // Title فقط یک بار
                            column.Item()
                                  .AlignCenter()
                                  .Text(title)
                                  .FontFamily("IRANSansWeb")
                                  .FontSize(16)
                                  .DirectionFromRightToLeft()
                                  .Bold();

                            column.Item().PaddingBottom(20);

                            // جدول برای چند ستون
                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    for (int i = 0; i < columns; i++)
                                        c.RelativeColumn();
                                });

                                int printed = 0;

                                while (printed < quantity)
                                {
                                    for (int col = 0; col < columns; col++)
                                    {
                                        if (printed >= quantity)
                                        {
                                            table.Cell().Element(x => x.Height(barcodeHeightMm));
                                            continue;
                                        }

                                        table.Cell()
                                            .PaddingBottom(1, Unit.Centimetre)
                                            .Padding(spacingMm)
                                            .AlignCenter()
                                            .Height(barcodeHeightMm, Unit.Millimetre)
                                            .Image(imageBytes, ImageScaling.FitArea);

                                        printed++;
                                    }
                                }
                            });
                        });
                    });
                });

                return document.GeneratePdf();
            }
            catch
            {
                throw;
            }
        }
    }
}

