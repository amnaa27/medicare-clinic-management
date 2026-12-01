using ClosedXML.Excel;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Services.Implementation;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services.Interface;

public interface IReportService
{
    Task<ReportData> GetReportAsync();
    byte[] ExportExcel(ReportData data);
    byte[] ExportPdf(ReportData data);
}
