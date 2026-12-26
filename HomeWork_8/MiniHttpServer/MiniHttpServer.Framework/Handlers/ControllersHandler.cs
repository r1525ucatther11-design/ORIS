using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.Handlers
{
    public class ControllersHandler : RequestHandler
    {
        private readonly RouteResolver _routeResolver;
        private readonly IUserSessionService _sessionService;

        public ControllersHandler(Assembly assembly, IUserSessionService sessionService)
        {
            _routeResolver = new RouteResolver(assembly);
            _sessionService = sessionService;
        }

        public override async Task HandleAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            string path = request.Url?.LocalPath ?? "/";

            if (path.Contains("."))
            {
                await HandleNextAsync(context);
                return;
            }

            var resolved = _routeResolver.Resolve(path, request.HttpMethod);
            if (resolved == null)
            {
                await HandleNextAsync(context);
                return;
            }

            bool requiresAuth = resolved.ControllerType.IsDefined(typeof(AuthorizeAttribute), true) ||
                                resolved.Method.IsDefined(typeof(AuthorizeAttribute), true);

            if (requiresAuth)
            {
                string? sessionId = request.Cookies["sessionId"]?.Value;
                if (_sessionService.GetUserId(sessionId) == null)
                {
                    response.StatusCode = 401;
                    response.Close();
                    return;
                }
            }

            var instance = Activator.CreateInstance(resolved.ControllerType);
            if (instance is BaseController baseController)
            {
                baseController.Initialize(context, _sessionService);
            }

            var parameters = resolved.Method.GetParameters();
            var query = request.QueryString;
            var formData = new Dictionary<string, string>();

            if (request.HttpMethod == "POST")
            {
                using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
                string body = await reader.ReadToEndAsync();
                formData = FormParser.Parse(body);
            }

            object?[] args = ParameterBinder.Bind(
                parameters,
                request.HttpMethod,
                null,
                formData,
                name => query[name]);

            try
            {
                var result = resolved.Method.Invoke(instance, args);

                if (result is Task<IHttpResult> taskResult)
                    result = await taskResult;

                if (result is IHttpResult httpResult)
                {
                    await httpResult.ExecuteAsync(context.Response);
                    context.Response.Close();
                }
                else
                {
                    await HandleNextAsync(context);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в контроллере: {ex.InnerException?.Message ?? ex.Message}");
                response.StatusCode = 500;
                response.Close();
            }
        }
    }
}