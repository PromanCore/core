using System.Globalization;
using System.Text.Json;
using ProMan.Application.Common.Interfaces;
using ProMan.Application.Common.Models.Reports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProMan.Infrastructure.Services.PDF;

public class PdfGenerationService : IPdfGenerationService
{
    private const string AccentBlue = "#1D4ED8";
    private const string HighPriority = "High";
    private const string MediumPriority = "Medium";
    private const string LowPriority = "Low";

    static PdfGenerationService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task<byte[]> GeneratePdfAsync(ReportContentDto report)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.MarginTop(25, Unit.Millimetre);
                page.MarginBottom(20, Unit.Millimetre);
                page.MarginHorizontal(20, Unit.Millimetre);
                page.DefaultTextStyle(TextStyle.Default.FontSize(10));

                page.Header().Element(container => ComposeHeader(container, report));
                page.Content().PaddingVertical(10).Element(container => ComposeBody(container, report));
                page.Footer().Element(container => ComposeFooter(container, report));
            });
        });

        return Task.FromResult(document.GeneratePdf());
    }

    private static void ComposeHeader(IContainer container, ReportContentDto report)
    {
        container.Column(column =>
        {
            column.Spacing(3);
            column.Item().Text("ProMan").Bold().FontSize(24);
            column.Item().Text(report.Header.ProjectName).Bold().FontSize(16);
            column.Item().Text(report.Header.ReportType).FontSize(14);
            column.Item().Text(
                    $"Generated {report.Header.GeneratedAt:yyyy-MM-dd HH:mm} UTC by {report.Header.GeneratedBy}")
                .FontSize(10)
                .FontColor(Colors.Grey.Medium);
            column.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
        });
    }

    private static void ComposeFooter(IContainer container, ReportContentDto report)
    {
        container.Column(column =>
        {
            column.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            column.Item().PaddingTop(4).Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Analysis version: ").SemiBold();
                    text.Span(BuildVersionFooter(report.Metadata));
                });

                row.RelativeItem().AlignCenter().Text(report.GeneratedAt.ToString("yyyy-MM-dd HH:mm 'UTC'"));

                row.RelativeItem().AlignRight().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        });
    }

    private static void ComposeBody(IContainer container, ReportContentDto report)
    {
        container.Column(column =>
        {
            column.Spacing(18);

            if (string.Equals(report.ReportType, "Full Project Summary", StringComparison.Ordinal))
            {
                column.Item().Element(ComposeTableOfContents);
                column.Item().PageBreak();

                ComposeFullSummaryModules(column, report);
                column.Item().Element(section => ComposeRecommendationsSection(section, report.Recommendations));
                return;
            }

            column.Item().Element(section => ComposeJsonSection(section, "INPUT DATA SUMMARY", report.InputSummary));
            column.Item().Element(section => ComposeJsonSection(section, "ANALYSIS RESULTS", report.AnalysisResults));
            column.Item().Element(section => ComposeRecommendationsSection(section, report.Recommendations));
        });

        void ComposeTableOfContents(IContainer tocContainer)
        {
            tocContainer.Column(column =>
            {
                column.Spacing(8);
                column.Item().Element(section => ComposeSectionTitle(section, "TABLE OF CONTENTS"));
                column.Item().PaddingTop(8).Column(entries =>
                {
                    entries.Spacing(8);
                    foreach (var entry in GetTableOfContentsEntries(report))
                    {
                        entries.Item().Row(row =>
                        {
                            row.AutoItem().Text("•");
                            row.RelativeItem().PaddingLeft(8).Text(entry).FontSize(11);
                        });
                    }
                });
            });
        }
    }

    private static void ComposeFullSummaryModules(ColumnDescriptor column, ReportContentDto report)
    {
        column.Item().Element(section => ComposeJsonSection(section, "INPUT DATA SUMMARY", report.InputSummary));

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "teamOptimization", out var teamOptimization)
            && teamOptimization.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            AddModuleSection(column, "TEAM OPTIMIZATION", teamOptimization);
        }

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "riskAnalysis", out var riskAnalysis)
            && riskAnalysis.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            AddModuleSection(column, "RISK ANALYSIS", riskAnalysis);
        }

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "successPrediction", out var successPrediction)
            && successPrediction.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            AddModuleSection(column, "SUCCESS PREDICTION", successPrediction);
        }

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "crossModuleInsights", out var insights)
            && insights.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            column.Item().PageBreak();
            column.Item().Element(container => ComposeModuleSeparator(container, "CROSS-MODULE INSIGHTS"));
            column.Item().PageBreak();
            column.Item().Element(section => ComposeJsonSection(section, "CROSS-MODULE INSIGHTS", insights));
        }

        static void AddModuleSection(ColumnDescriptor descriptor, string title, JsonElement data)
        {
            descriptor.Item().PageBreak();
            descriptor.Item().Element(container => ComposeModuleSeparator(container, title));
            descriptor.Item().PageBreak();
            descriptor.Item().Element(section => ComposeJsonSection(section, title, data));
        }
    }

    private static IReadOnlyList<string> GetTableOfContentsEntries(ReportContentDto report)
    {
        var entries = new List<string>
        {
            "Input Data Summary"
        };

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "teamOptimization", out var teamOptimization)
            && teamOptimization.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            entries.Add("Team Optimization");
        }

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "riskAnalysis", out var riskAnalysis)
            && riskAnalysis.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            entries.Add("Risk Analysis");
        }

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "successPrediction", out var successPrediction)
            && successPrediction.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            entries.Add("Success Prediction");
        }

        if (TryGetPropertyIgnoreCase(report.AnalysisResults, "crossModuleInsights", out var insights)
            && insights.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            entries.Add("Cross-Module Insights");
        }

        entries.Add("Recommendations");
        return entries;
    }

    private static void ComposeModuleSeparator(IContainer container, string title)
    {
        container
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Background(Colors.Blue.Lighten5)
            .Padding(30)
            .AlignMiddle()
            .AlignCenter()
            .Column(column =>
            {
                column.Spacing(10);
                column.Item().Text("MODULE").FontSize(14).Bold().FontColor(Colors.Blue.Darken2);
                column.Item().Text(title).FontSize(24).Bold();
                column.Item().Text("Structured export section").FontSize(11).FontColor(Colors.Grey.Medium);
            });
    }

    private static void ComposeJsonSection(IContainer container, string title, JsonElement element)
    {
        container.Column(column =>
        {
            column.Spacing(10);
            column.Item().Element(section => ComposeSectionTitle(section, title));
            column.Item().Element(content => ComposeJsonElement(content, title, element));
        });
    }

    private static void ComposeSectionTitle(IContainer container, string title)
    {
        container.Row(row =>
        {
            row.AutoItem().Text(title).FontSize(14).Bold().FontColor(AccentBlue);
            row.RelativeItem().PaddingLeft(8).AlignMiddle().LineHorizontal(1).LineColor(Colors.Blue.Lighten2);
        });
    }

    private static void ComposeRecommendationsSection(
        IContainer container,
        IReadOnlyList<ReportRecommendationDto> recommendations)
    {
        container.Column(column =>
        {
            column.Spacing(10);
            column.Item().Element(section => ComposeSectionTitle(section, "RECOMMENDATIONS"));

            if (recommendations.Count == 0)
            {
                column.Item().Text("No recommendations available.");
                return;
            }

            foreach (var group in recommendations
                         .GroupBy(recommendation => NormalizePriority(recommendation.Priority))
                         .OrderBy(group => GetPriorityOrder(group.Key)))
            {
                column.Item().Element(section => ComposeRecommendationGroup(section, group.Key, group.ToArray()));
            }
        });
    }

    private static void ComposeRecommendationGroup(
        IContainer container,
        string priority,
        IReadOnlyList<ReportRecommendationDto> recommendations)
    {
        var (backgroundColor, textColor, label) = priority switch
        {
            HighPriority => ("#FEE2E2", "#991B1B", "HIGH PRIORITY"),
            MediumPriority => ("#FEF3C7", "#92400E", "MEDIUM PRIORITY"),
            _ => ("#DCFCE7", "#166534", "LOW PRIORITY")
        };

        container.Column(column =>
        {
            column.Spacing(6);
            column.Item()
                .Background(backgroundColor)
                .Padding(8)
                .CornerRadius(4)
                .Text(label)
                .Bold()
                .FontColor(textColor);

            var index = 1;
            foreach (var recommendation in recommendations)
            {
                var currentIndex = index++;
                column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(content =>
                {
                    content.Spacing(4);
                    content.Item().Text($"{currentIndex}. {recommendation.Recommendation}").SemiBold();
                    if (!string.IsNullOrWhiteSpace(recommendation.ExpectedImpact))
                    {
                        content.Item().Text(text =>
                        {
                            text.Span("Expected impact: ").SemiBold();
                            text.Span(recommendation.ExpectedImpact);
                        });
                    }

                    if (!string.IsNullOrWhiteSpace(recommendation.Category))
                        content.Item().Text($"Category: {recommendation.Category}").FontColor(Colors.Grey.Darken1);
                });
            }
        });
    }

    private static void ComposeJsonElement(IContainer container, string key, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                ComposeObject(container, element);
                break;
            case JsonValueKind.Array:
                ComposeArray(container, key, element);
                break;
            default:
                ComposeScalarValue(container, key, element);
                break;
        }
    }

    private static void ComposeObject(IContainer container, JsonElement element)
    {
        var properties = element.EnumerateObject().ToArray();
        var scalarProperties = properties.Where(property => IsScalar(property.Value)).ToArray();
        var complexProperties = properties.Where(property => !IsScalar(property.Value)).ToArray();

        container.Column(column =>
        {
            column.Spacing(8);

            if (scalarProperties.Length > 0)
            {
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(180);
                        columns.RelativeColumn();
                    });

                    foreach (var property in scalarProperties)
                    {
                        table.Cell().Element(CellStyle).Text(FormatLabel(property.Name)).SemiBold();
                        table.Cell().Element(CellStyle).Element(valueContainer => ComposeScalarValue(valueContainer, property.Name, property.Value));
                    }
                });
            }

            foreach (var property in complexProperties)
            {
                column.Item().PaddingTop(4).Text(FormatLabel(property.Name)).FontSize(11).Bold().FontColor(Colors.Grey.Darken2);
                column.Item().PaddingLeft(10).Element(nested => ComposeJsonElement(nested, property.Name, property.Value));
            }
        });
    }

    private static void ComposeArray(IContainer container, string key, JsonElement element)
    {
        var items = element.EnumerateArray().ToArray();
        if (items.Length == 0)
        {
            container.Text("No entries.");
            return;
        }

        if (items.All(IsScalar))
        {
            container.Column(column =>
            {
                column.Spacing(4);
                foreach (var item in items)
                {
                    column.Item().Row(row =>
                    {
                        row.AutoItem().Text("•");
                        row.RelativeItem().PaddingLeft(8).Element(value => ComposeScalarValue(value, key, item));
                    });
                }
            });
            return;
        }

        if (items.All(item => item.ValueKind == JsonValueKind.Object && item.EnumerateObject().All(property => IsScalar(property.Value))))
        {
            ComposeObjectArrayTable(container, key, items);
            return;
        }

        container.Column(column =>
        {
            column.Spacing(8);
            for (var index = 0; index < items.Length; index++)
            {
                column.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(content =>
                {
                    content.Spacing(6);
                    content.Item().Text($"{FormatLabel(key)} {index + 1}").SemiBold();
                    content.Item().Element(nested => ComposeJsonElement(nested, key, items[index]));
                });
            }
        });
    }

    private static void ComposeObjectArrayTable(IContainer container, string key, IReadOnlyList<JsonElement> items)
    {
        var headers = items[0]
            .EnumerateObject()
            .Select(property => property.Name)
            .ToArray();

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var _ in headers)
                    columns.RelativeColumn();
            });

            foreach (var header in headers)
            {
                table.Cell().Element(TableHeaderStyle).Text(FormatLabel(header)).SemiBold().FontColor(Colors.White);
            }

            foreach (var item in items)
            {
                foreach (var header in headers)
                {
                    table.Cell().Element(CellStyle).Element(valueContainer =>
                    {
                        if (item.TryGetProperty(header, out var propertyValue))
                        {
                            ComposeScalarValue(valueContainer, header, propertyValue);
                        }
                        else
                        {
                            valueContainer.Text("-");
                        }
                    });
                }
            }
        });
    }

    private static void ComposeScalarValue(IContainer container, string key, JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
        {
            container.Text("-");
            return;
        }

        if (ShouldRenderScore(key, element, out var score))
        {
            var (backgroundColor, fontColor) = GetScoreColors(score);
            container
                .AlignLeft()
                .Background(backgroundColor)
                .PaddingHorizontal(6)
                .PaddingVertical(3)
                .CornerRadius(4)
                .Text($"{score}/100")
                .SemiBold()
                .FontColor(fontColor);
            return;
        }

        if (IsLevelLikeKey(key) && element.ValueKind == JsonValueKind.String)
        {
            var value = element.GetString() ?? string.Empty;
            var (backgroundColor, fontColor) = GetLevelColors(key, value);
            container
                .AlignLeft()
                .Background(backgroundColor)
                .PaddingHorizontal(6)
                .PaddingVertical(3)
                .CornerRadius(4)
                .Text(value)
                .SemiBold()
                .FontColor(fontColor);
            return;
        }

        var text = element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => "Yes",
            JsonValueKind.False => "No",
            _ => element.GetRawText()
        };

        container.Text(text);
    }

    private static bool IsScalar(JsonElement element)
    {
        return element.ValueKind is JsonValueKind.String
            or JsonValueKind.Number
            or JsonValueKind.True
            or JsonValueKind.False
            or JsonValueKind.Null;
    }

    private static bool ShouldRenderScore(string key, JsonElement element, out int score)
    {
        score = 0;
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out score))
            return false;

        if (score is < 0 or > 100)
            return false;

        var normalizedKey = key.Replace("_", string.Empty, StringComparison.OrdinalIgnoreCase);
        return normalizedKey.Contains("score", StringComparison.OrdinalIgnoreCase)
               || normalizedKey.Contains("probability", StringComparison.OrdinalIgnoreCase)
               || normalizedKey.Contains("clarity", StringComparison.OrdinalIgnoreCase)
               || normalizedKey.Contains("stability", StringComparison.OrdinalIgnoreCase)
               || normalizedKey.Contains("alignment", StringComparison.OrdinalIgnoreCase)
               || normalizedKey.Contains("readiness", StringComparison.OrdinalIgnoreCase)
               || normalizedKey.Contains("benchmarks", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLevelLikeKey(string key)
    {
        return key.Contains("level", StringComparison.OrdinalIgnoreCase)
               || key.Contains("severity", StringComparison.OrdinalIgnoreCase)
               || key.Contains("priority", StringComparison.OrdinalIgnoreCase)
               || key.Contains("confidence", StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatLabel(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        var withSpaces = System.Text.RegularExpressions.Regex.Replace(key, "([a-z0-9])([A-Z])", "$1 $2");
        withSpaces = withSpaces.Replace("_", " ", StringComparison.Ordinal);
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(withSpaces.ToLowerInvariant());
    }

    private static string BuildVersionFooter(JsonElement metadata)
    {
        if (TryGetPropertyIgnoreCase(metadata, "analysisVersion", out var analysisVersion)
            && analysisVersion.ValueKind == JsonValueKind.Number
            && analysisVersion.TryGetInt32(out var version))
        {
            return $"v{version}";
        }

        if (TryGetPropertyIgnoreCase(metadata, "latestAnalysisVersions", out var latestVersions)
            && latestVersions.ValueKind == JsonValueKind.Object)
        {
            return "Multiple";
        }

        return "N/A";
    }

    private static int GetPriorityOrder(string priority)
    {
        return priority switch
        {
            HighPriority => 0,
            MediumPriority => 1,
            _ => 2
        };
    }

    private static string NormalizePriority(string? priority)
    {
        return priority?.Trim() switch
        {
            HighPriority => HighPriority,
            MediumPriority => MediumPriority,
            LowPriority => LowPriority,
            _ => LowPriority
        };
    }

    private static (string Background, string Foreground) GetScoreColors(int score)
    {
        return score switch
        {
            <= 25 => ("#FEE2E2", "#991B1B"),
            <= 50 => ("#FED7AA", "#9A3412"),
            <= 75 => ("#FEF3C7", "#92400E"),
            _ => ("#DCFCE7", "#166534")
        };
    }

    private static (string Background, string Foreground) GetLevelColors(string key, string value)
    {
        if (IsPositiveLevelKey(key))
        {
            return value.Trim().ToLowerInvariant() switch
            {
                "high" or "good" or "excellentfit" or "exceptional" => ("#DCFCE7", "#166534"),
                "medium" or "moderate" or "partialfit" => ("#FEF3C7", "#92400E"),
                "low" or "poorfit" => ("#FEE2E2", "#991B1B"),
                _ => ("#E0E7FF", "#1D4ED8")
            };
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "critical" or "high" => ("#FEE2E2", "#991B1B"),
            "warning" or "medium" or "moderate" => ("#FEF3C7", "#92400E"),
            "low" => ("#DCFCE7", "#166534"),
            _ => ("#E0E7FF", "#1D4ED8")
        };
    }

    private static bool IsPositiveLevelKey(string key)
    {
        return key.Contains("confidence", StringComparison.OrdinalIgnoreCase)
               || key.Contains("fit", StringComparison.OrdinalIgnoreCase)
               || key.Contains("potential", StringComparison.OrdinalIgnoreCase)
               || key.Contains("quality", StringComparison.OrdinalIgnoreCase)
               || key.Contains("delivery", StringComparison.OrdinalIgnoreCase)
               || key.Contains("performance", StringComparison.OrdinalIgnoreCase);
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten3)
            .PaddingVertical(6)
            .PaddingHorizontal(4);
    }

    private static IContainer TableHeaderStyle(IContainer container)
    {
        return container
            .Background(AccentBlue)
            .Padding(6);
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string propertyName, out JsonElement propertyValue)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    propertyValue = property.Value;
                    return true;
                }
            }
        }

        propertyValue = default;
        return false;
    }
}
// PDF Generation logic
