using ClosedXML.Excel;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services.Implementation;

public class ChartItem
{
    public string Label { get; set; } = "";
    public decimal Value { get; set; }
}
