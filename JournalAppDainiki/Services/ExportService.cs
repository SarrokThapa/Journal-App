using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using JournalAppDainiki.Data.Repositories;
using JournalAppDainiki.Data.Models;
using Markdig;
using QuestColors = QuestPDF.Helpers.Colors;

namespace JournalAppDainiki.Services
{
    public class ExportService
    {
        private readonly IJournalRepository _journalRepo;

        public ExportService(IJournalRepository journalRepo)
        {
            _journalRepo = journalRepo;
            
            // Required for QuestPDF
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // Export entries as PDF by date range
        public async Task<byte[]> ExportToPdfAsync(DateTime startDate, DateTime endDate)
        {
            var entries = await _journalRepo.GetByDateRangeAsync(startDate, endDate);
            
            if (entries.Count == 0)
                throw new InvalidOperationException("No entries found in the specified date range.");

            var pdfBytes = GeneratePdf(entries, startDate, endDate);
            return pdfBytes;
        }

        // Save PDF to file
        public async Task<string> SavePdfAsync(DateTime startDate, DateTime endDate, string? fileName = null)
        {
            var pdfBytes = await ExportToPdfAsync(startDate, endDate);
            
            // Generate filename if not provided
            fileName ??= $"Journal_Export_{startDate:yyyy-MM-dd}_to_{endDate:yyyy-MM-dd}.pdf";
            
            // Save to Downloads folder
            var downloadsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var filePath = Path.Combine(downloadsPath, fileName);
            
            await File.WriteAllBytesAsync(filePath, pdfBytes);
            
            return filePath;
        }

        private byte[] GeneratePdf(List<JournalEntry> entries, DateTime startDate, DateTime endDate)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(QuestColors.White);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                    // Header
                    page.Header()
                        .Text($"Journal Export: {startDate:MMMM d, yyyy} - {endDate:MMMM d, yyyy}")
                        .SemiBold().FontSize(16).FontColor(QuestColors.Blue.Darken2);

                    // Content
                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(column =>
                        {
                            var groupedEntries = entries
                                .OrderBy(e => e.EntryDateTime)
                                .GroupBy(e => e.EntryDate)
                                .OrderBy(g => g.Key);

                            foreach (var group in groupedEntries)
                            {
                                // Date Header
                                column.Item().PaddingTop(0.5f, Unit.Centimetre)
                                    .BorderBottom(1).BorderColor(QuestColors.Grey.Lighten2)
                                    .PaddingBottom(5)
                                    .Text(group.Key.ToString("dddd, MMMM d, yyyy"))
                                    .FontSize(14).SemiBold().FontColor(QuestColors.Blue.Medium);

                                foreach (var entry in group.OrderBy(e => e.EntryDateTime))
                                {
                                    // Title
                                    if (!string.IsNullOrWhiteSpace(entry.Title))
                                    {
                                        column.Item().PaddingTop(10)
                                            .Text(entry.Title)
                                            .FontSize(13).SemiBold();
                                    }

                                    // Time
                                    column.Item().PaddingTop(6)
                                        .Row(row =>
                                        {
                                            row.AutoItem().Text("Time: ").FontSize(10).FontColor(QuestColors.Grey.Darken1);
                                            row.AutoItem().Text(entry.EntryDateTime.ToString("h:mm tt")).FontSize(10);
                                        });

                                    // Mood
                                    column.Item().PaddingTop(6)
                                        .Row(row =>
                                        {
                                            row.AutoItem().Text("Mood: ").FontSize(10).FontColor(QuestColors.Grey.Darken1);
                                            row.AutoItem().Text($"{MoodConstants.GetMoodEmoji(entry.MoodCategory)} {entry.PrimaryMood}").FontSize(10);

                                            if (!string.IsNullOrWhiteSpace(entry.SecondaryMood1))
                                            {
                                                row.AutoItem().PaddingLeft(10).Text($", {entry.SecondaryMood1}").FontSize(10);
                                            }

                                            if (!string.IsNullOrWhiteSpace(entry.SecondaryMood2))
                                            {
                                                row.AutoItem().Text($", {entry.SecondaryMood2}").FontSize(10);
                                            }
                                        });

                                    // Tags
                                    if (entry.EntryTags.Any())
                                    {
                                        column.Item().PaddingTop(5)
                                            .Row(row =>
                                            {
                                                row.AutoItem().Text("Tags: ").FontSize(10).FontColor(QuestColors.Grey.Darken1);
                                                row.AutoItem().Text(string.Join(", ", entry.EntryTags.Select(et => et.Tag.Name))).FontSize(10);
                                            });
                                    }

                                    // Content
                                    column.Item().PaddingTop(10)
                                        .Text(ConvertMarkdownToPlainText(entry.Content))
                                        .FontSize(11).LineHeight(1.5f);

                                    var metadata = $"Word Count: {entry.WordCount} | Created: {entry.CreatedAt:g}";
                                    if (entry.UpdatedAt > entry.CreatedAt)
                                    {
                                        metadata += $" | Updated: {entry.UpdatedAt:g}";
                                    }

                                    // Metadata
                                    column.Item().PaddingTop(10)
                                        .Text(metadata)
                                        .FontSize(9).Italic().FontColor(QuestColors.Grey.Darken1);

                                    // Separator
                                    column.Item().PaddingTop(15)
                                        .LineHorizontal(0.5f);
                                }
                            }
                        });

                    // Footer
                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Page ").FontSize(9).FontColor(QuestColors.Grey.Medium);
                            x.CurrentPageNumber().FontSize(9).FontColor(QuestColors.Grey.Medium);
                            x.Span(" of ").FontSize(9).FontColor(QuestColors.Grey.Medium);
                            x.TotalPages().FontSize(9).FontColor(QuestColors.Grey.Medium);
                        });
                });
            });

            return document.GeneratePdf();
        }

        private string ConvertMarkdownToPlainText(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown))
                return string.Empty;

            // Convert Markdown to HTML
            var html = Markdown.ToHtml(markdown);
            
            // Strip HTML tags for plain text
            var plainText = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", string.Empty);
            
            // Decode HTML entities
            plainText = System.Net.WebUtility.HtmlDecode(plainText);
            
            return plainText;
        }
    }
}
