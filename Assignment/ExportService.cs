using MUDBLAZORSPRINT2.Assignment;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

public class ExportService
{
    public byte[] GenerateEmployeePdf(IEnumerable<ColumnData> employees, string fileName)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily());

                page.Header().Text("Employee Export Report").FontSize(20).SemiBold().FontColor(Colors.Blue.Medium);

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3); 
                        columns.RelativeColumn(4); 
                        columns.RelativeColumn(3); 
                        columns.RelativeColumn(2); 
                    });

                    table.Header(header =>
                    {
                        header.Cell().BorderBottom(1).Text("Name").SemiBold();
                        header.Cell().BorderBottom(1).Text("Email").SemiBold();
                        header.Cell().BorderBottom(1).Text("Department").SemiBold();
                        header.Cell().BorderBottom(1).Text("Status").SemiBold();
                    });

                    foreach (var emp in employees)
                    {
                        // CRITICAL: The ?? "N/A" prevents the PDF engine from crashing on empty data
                        table.Cell().PaddingVertical(2).Text(emp.DisplayName ?? "N/A");
                        table.Cell().PaddingVertical(2).Text(emp.WorkEmail ?? "N/A");
                        table.Cell().PaddingVertical(2).Text(emp.Department ?? "N/A");
                        table.Cell().PaddingVertical(2).Text(emp.cloudLifecycleState ?? "N/A");
                    }
                });
            });
        }).GeneratePdf();
    }
}