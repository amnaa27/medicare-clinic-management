using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementation;

public class CalendarEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public string Color { get; set; } = "";
}
