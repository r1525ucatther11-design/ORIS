using System;
using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers
{
    [Controller]
    public class AuthController : BaseController
    {
        [Post]
        public IHttpResult Login(string login, string password)
        {
            if (login != "student" || password != "test123")
                return Json(new { Success = false, Message = "Неверный логин или пароль" }, 401);

            string sessionId = SessionService.CreateSession(1);
            var cookie = new Cookie("sessionId", sessionId, "/") { HttpOnly = true };
            Context.Response.SetCookie(cookie);

            return Json(new { Success = true, Message = "Вход выполнен" });
        }

        [Post]
        public IHttpResult Logout()
        {
            string? sessionId = Context.Request.Cookies["sessionId"]?.Value;
            SessionService.RemoveSession(sessionId);

            var cookie = new Cookie("sessionId", "", "/") { Expires = DateTime.UtcNow.AddDays(-1) };
            Context.Response.SetCookie(cookie);

            return Json(new { Success = true, Message = "Выход выполнен" });
        }
    }
}