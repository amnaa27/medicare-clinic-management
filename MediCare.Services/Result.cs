using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class Result
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public Appointment? Appointment { get; set; }

    public static Result Success(Appointment a) { return new Result { Ok = true, Appointment = a }; }
    public static Result Fail(string error) { return new Result { Ok = false, Error = error }; }
}
