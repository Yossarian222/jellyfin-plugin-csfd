using System.IO;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Csfd.Api;

/// <summary>
/// Wholphinix vzhľad pre Jellyfin web / Jellyfin Media Player: skript, ktorý načíta JavaScript Injector
/// (<c>/Csfd/Web/wholphinix.js</c>). Súbor je verejný – neobsahuje nič tajné, dáta si berie s tokenom prihláseného používateľa.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("Csfd/Web")]
public class CsfdWebController : ControllerBase
{
    private const string ScriptResource = "Jellyfin.Plugin.Csfd.Web.wholphinix.js";

    [HttpGet("wholphinix.js")]
    [Produces("application/javascript")]
    public ActionResult Script()
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ScriptResource);
        if (stream is null)
        {
            return NotFound();
        }

        // Krátka cache: nová verzia pluginu sa prejaví do pár minút aj bez vymazania cache klienta.
        Response.Headers.CacheControl = "public, max-age=300";
        return File(stream, "application/javascript; charset=utf-8");
    }
}
