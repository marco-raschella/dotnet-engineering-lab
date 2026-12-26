using EngineeringLab.Api;
using Microsoft.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<BookingStore>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

var bookings = app.MapGroup("/bookings");

bookings.MapGet("/{id}", (string id, BookingStore store, HttpResponse response) =>
{
    if (store.Find(id) is not { } snapshot)
    {
        return Results.NotFound();
    }

    response.GetTypedHeaders().ETag = snapshot.Tag;
    return Results.Ok(snapshot.View);
});

bookings.MapPost("/{id}", (string id, ReservationRequest request, BookingStore store, HttpContext context) =>
{
    if (store.Find(id) is null)
    {
        return Results.NotFound();
    }

    if (request.Seats <= 0)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["seats"] = ["Seats must be greater than zero."]
        });
    }

    var header = context.Request.Headers.IfMatch;
    if (header.Count == 0)
    {
        return Results.Problem(statusCode: StatusCodes.Status428PreconditionRequired, title: "Send an If-Match header.");
    }

    if (!EntityTagHeaderValue.TryParseStrictList([header.ToString()], out var tags)
        || tags.Count == 0
        || (tags.Count > 1 && tags.Contains(EntityTagHeaderValue.Any)))
    {
        return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid If-Match header.");
    }

    var result = store.Reserve(id, request.Seats, tags);
    if (result.Status == ReservationStatus.Stale)
    {
        return Results.Problem(statusCode: StatusCodes.Status412PreconditionFailed, title: "Booking version changed.");
    }

    if (result.Status == ReservationStatus.Full)
    {
        return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Insufficient seats.");
    }

    context.Response.GetTypedHeaders().ETag = result.Snapshot.Tag;
    return Results.Ok(result.Snapshot.View);
});

app.Run();

public partial class Program;

internal sealed record ReservationRequest(int Seats);
