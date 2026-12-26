using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;

namespace MiniHttpServer.Controllers
{
    [Controller]
    public class UserController : BaseController
    {
        [Get]
        public async Task<IHttpResult> List()
        {
            string connectionString = ConfigurationManager.Instance.Settings.ConnectionString;
            IOrmContext orm = new OrmContext(connectionString);
            IReadOnlyList<User> users = await orm.GetAllAsync<User>("Users");
            return Page("User/List.html", new { Users = users });
        }

        [Get]
        [Authorize]
        public IHttpResult Profile()
        {
            return Html("<h1>Личный кабинет</h1>");
        }
    }
}