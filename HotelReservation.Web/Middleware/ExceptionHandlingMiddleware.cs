using HotelReservation.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (status, title, detail) = ex switch
        {
            ClientIntrouvableException or TypeChambreIntrouvableException or KeyNotFoundException =>
                (StatusCodes.Status404NotFound, "Ressource introuvable", ex.Message),

            AucuneDisponibiliteException
                or EmailDejaUtiliseException
                or NumeroChambreDejaUtiliseException
                or ReferenceDejaUtiliseeException
                or InvalidOperationException =>
                (StatusCodes.Status409Conflict, "Conflit métier", ex.Message),

            CapaciteDepasseeException or ArgumentException or FormatException =>
                (StatusCodes.Status400BadRequest, "Requête invalide", ex.Message),

            UnauthorizedAccessException =>
                (StatusCodes.Status401Unauthorized, "Non autorisé", ex.Message),

            _ => (StatusCodes.Status500InternalServerError, "Erreur interne du serveur", "Une erreur inattendue est survenue.")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(ex, "Erreur non gérée sur {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    }
}
