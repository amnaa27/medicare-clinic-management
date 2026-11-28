using ClosedXML.Excel;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services;

public class ChartItem
{
    public string Label { get; set; } = "";
    public decimal Value { get; set; }
}

public class ReportData
{
    public int TotalAppointments { get; set; }
    public int ActiveDoctors { get; set; }
    public int TotalPatients { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<ChartItem> Monthly { get; set; } = new();
    public List<ChartItem> PopularDoctors { get; set; } = new();
    public List<ChartItem> PopularSpecializations { get; set; } = new();
    public List<ChartItem> Demographics { get; set; } = new();
    public List<ChartItem> MonthlyRevenue { get; set; } = new();
}

public interface IReportService
{
    Task<ReportData> GetReportAsync();
    byte[] ExportExcel(ReportData data);
    byte[] ExportPdf(ReportData data);
}

public class ReportService : IReportService
{
    private readonly IUnitOfWork _uow;

    public ReportService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<ReportData> GetReportAsync()
    {
        var data = new ReportData();

        var appointments = await _uow.Appointments.Query()
            .Include(a => a.Doctor).ThenInclude(d => d!.User)
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .ToListAsync();

        data.TotalAppointments = appointments.Count;
        data.ActiveDoctors = await _uow.Doctors.Query().CountAsync(d => d.IsApproved);
        data.TotalPatients = await _uow.Patients.Query().CountAsync();

        // revenue = fee of every completed or confirmed appointment
        var paid = appointments.Where(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Confirmed).ToList();
        data.TotalRevenue = paid.Sum(a => a.Doctor!.ConsultationFee);

        // last 6 months
        for (int i = 5; i >= 0; i--)
        {
            var month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-i);
            var label = month.ToString("MMM");
            data.Monthly.Add(new ChartItem { Label = label, Value = appointments.Count(a => a.Start.Year == month.Year && a.Start.Month == month.Month) });
            data.MonthlyRevenue.Add(new ChartItem { Label = label, Value = paid.Where(a => a.Start.Year == month.Year && a.Start.Month == month.Month).Sum(a => a.Doctor!.ConsultationFee) });
        }

        data.PopularDoctors = appointments.GroupBy(a => a.Doctor!.User!.FullName)
            .Select(g => new ChartItem { Label = g.Key, Value = g.Count() })
            .OrderByDescending(x => x.Value).Take(5).ToList();

        data.PopularSpecializations = appointments.GroupBy(a => a.Doctor!.Specialization!.Name)
            .Select(g => new ChartItem { Label = g.Key, Value = g.Count() })
            .OrderByDescending(x => x.Value).ToList();

        // patient age groups
        var patients = await _uow.Patients.Query().ToListAsync();
        int g1 = 0, g2 = 0, g3 = 0, g4 = 0;
        foreach (var p in patients)
        {
            if (p.DateOfBirth == null) continue;
            int age = DateTime.Today.Year - p.DateOfBirth.Value.Year;
            if (age <= 30) g1++;
            else if (age <= 45) g2++;
            else if (age <= 60) g3++;
            else g4++;
        }
        data.Demographics.Add(new ChartItem { Label = "18-30", Value = g1 });
        data.Demographics.Add(new ChartItem { Label = "31-45", Value = g2 });
        data.Demographics.Add(new ChartItem { Label = "46-60", Value = g3 });
        data.Demographics.Add(new ChartItem { Label = "60+", Value = g4 });
        return data;
    }

    public byte[] ExportExcel(ReportData data)
    {
        using var workbook = new XLWorkbook();

        var summary = workbook.Worksheets.Add("Summary");
        summary.Cell(1, 1).Value = "MediCare report";
        summary.Cell(3, 1).Value = "Appointments";
        summary.Cell(3, 2).Value = data.TotalAppointments;
        summary.Cell(4, 1).Value = "Active doctors";
        summary.Cell(4, 2).Value = data.ActiveDoctors;
        summary.Cell(5, 1).Value = "Patients";
        summary.Cell(5, 2).Value = data.TotalPatients;
        summary.Cell(6, 1).Value = "Revenue (EGP)";
        summary.Cell(6, 2).Value = data.TotalRevenue;

        AddSheet(workbook, "Monthly", "Month", "Appointments", data.Monthly);
        AddSheet(workbook, "Revenue", "Month", "Revenue (EGP)", data.MonthlyRevenue);
        AddSheet(workbook, "Popular doctors", "Doctor", "Appointments", data.PopularDoctors);
        AddSheet(workbook, "Specializations", "Specialization", "Appointments", data.PopularSpecializations);
        AddSheet(workbook, "Demographics", "Age group", "Patients", data.Demographics);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private void AddSheet(XLWorkbook workbook, string name, string col1, string col2, List<ChartItem> items)
    {
        var sheet = workbook.Worksheets.Add(name);
        sheet.Cell(1, 1).Value = col1;
        sheet.Cell(1, 2).Value = col2;
        int row = 2;
        foreach (var item in items)
        {
            sheet.Cell(row, 1).Value = item.Label;
            sheet.Cell(row, 2).Value = item.Value;
            row++;
        }
    }

    public byte[] ExportPdf(ReportData data)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Header().Text("MediCare - Reports and analytics").FontSize(20).Bold();
                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    col.Item().Text("Generated on " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                    col.Item().Text("Appointments: " + data.TotalAppointments);
                    col.Item().Text("Active doctors: " + data.ActiveDoctors);
                    col.Item().Text("Patients: " + data.TotalPatients);
                    col.Item().Text("Revenue: EGP " + data.TotalRevenue.ToString("N0"));
                    AddSection(col, "Monthly appointments", data.Monthly);
                    AddSection(col, "Monthly revenue (EGP)", data.MonthlyRevenue);
                    AddSection(col, "Popular doctors", data.PopularDoctors);
                    AddSection(col, "Popular specializations", data.PopularSpecializations);
                    AddSection(col, "Patient demographics", data.Demographics);
                });
            });
        });

        return document.GeneratePdf();
    }

    private void AddSection(ColumnDescriptor col, string title, List<ChartItem> items)
    {
        col.Item().PaddingTop(10).Text(title).FontSize(14).Bold();
        foreach (var item in items)
        {
            col.Item().Text(item.Label + ": " + item.Value.ToString("N0"));
        }
    }
}
