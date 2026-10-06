using System.Security.Claims;
using Chess.Api.Auth;
using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Usuarios;

namespace Chess.Api.Endpoints;

/// <summary>
/// Endpoints mínimos de autenticación (Fase 9). Son delgados: delegan en los
/// casos de uso de Application y en <see cref="JwtService"/>; no contienen
/// hashing, reglas de autenticación ni acceso directo a la persistencia.
/// </summary>
public static class AuthEndpoints
{
    public sealed record RegistrarPeticion(string Nombre, string Correo, string Contrasena);

    public sealed record IniciarSesionPeticion(string Correo, string Contrasena);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auth");

        grupo.MapPost("/register", async (RegistrarPeticion peticion, RegistrarUsuario caso, CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(
                new RegistrarUsuarioCommand(peticion.Nombre, peticion.Correo, peticion.Contrasena), ct);

            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code == ErrorCode.CorreoOcupado
                    ? Results.Conflict(new { error = resultado.Error!.Value.Message })
                    : Results.BadRequest(new { error = resultado.Error!.Value.Message });
            }

            return Results.Created("/api/auth/register", new { usuario = resultado.Value });
        });

        grupo.MapPost("/login", async (IniciarSesionPeticion peticion, IniciarSesion caso, JwtService jwt, CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(
                new IniciarSesionCommand(peticion.Correo, peticion.Contrasena), ct);

            if (resultado.IsFailure)
            {
                // Genérica a propósito: no revela si el correo existe o la
                // contraseña falló (el caso de uso devuelve siempre el mismo error).
                return Results.Json(
                    new { error = "Correo o contraseña incorrectos." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var token = jwt.GenerarToken(resultado.Value!);
            return Results.Ok(new
            {
                token = token.Token,
                expiraEn = token.ExpiraEn,
                usuario = resultado.Value,
            });
        });

        // Endpoint protegido que devuelve la identidad autenticada. La identidad
        // procede del token (claims + ICurrentUser), no de datos del cliente.
        grupo.MapGet("/me", (HttpContext http, ICurrentUser usuarioActual) =>
            Results.Ok(new
            {
                idUsuario = usuarioActual.IdUsuario,
                nombre = http.User.FindFirstValue("name"),
                correo = http.User.FindFirstValue("email"),
            })).RequireAuthorization();

        return app;
    }
}