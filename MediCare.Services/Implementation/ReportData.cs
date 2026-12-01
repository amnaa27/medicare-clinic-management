using ClosedXML.Excel;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services.Implementation;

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
