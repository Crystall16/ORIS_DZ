using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public class UserController : BaseController
{
    [Get]
    [Authorize]
    public IHttpResult Profile()
    {
        return Html("<h1>Личный кабинет</h1>");
    }
}
