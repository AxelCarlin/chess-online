using System.Security.Claims;
using Chess.Api.Auth;
using Microsoft.AspNetCore.Http;

namespace Chess.Tests.Api;

public class HttpContextCurrentUserTests
{
    [Fact]
    public void Usuario_autenticado_devuelve_su_id_del_claim_sub()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(new[] { new Claim("sub", "77") }, "Bearer"));
        var acceso = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = principal },
        };

        var actual = new HttpContextCurrentUser(acceso);

        Assert.Equal(77, actual.IdUsuario);
    }

    [Fact]
    public void Peticion_anonima_devuelve_null()
    {
        var acceso = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };

        var actual = new HttpContextCurrentUser(acceso);

        Assert.Null(actual.IdUsuario);
    }

    [Fact]
    public void Sin_httpcontext_devuelve_null()
    {
        var actual = new HttpContextCurrentUser(new HttpContextAccessor());

        Assert.Null(actual.IdUsuario);
    }
}