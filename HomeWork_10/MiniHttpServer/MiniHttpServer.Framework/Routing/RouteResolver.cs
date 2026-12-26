using System;
using System.Linq;
using System.Reflection;
using MiniHttpServer.Framework.Attributes;

namespace MiniHttpServer.Framework.Routing
{
    public class ResolvedRoute
    {
        public Type ControllerType { get; init; } = null!;
        public MethodInfo Method { get; init; } = null!;
    }

    public class RouteResolver
    {
        private readonly Assembly _assembly;

        public RouteResolver(Assembly assembly)
        {
            _assembly = assembly;
        }

        public ResolvedRoute? Resolve(string path, string httpMethod)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length < 2) return null;

            string rawName = segments[0];
            string controllerName = char.ToUpper(rawName[0]) + rawName.Substring(1) + "Controller";
            string methodName = segments[1];

            var controllerType = _assembly.GetTypes()
                .FirstOrDefault(t => t.Name.Equals(controllerName, StringComparison.OrdinalIgnoreCase)
                                     && t.GetCustomAttribute<ControllerAttribute>() != null);

            if (controllerType == null) return null;

            var method = controllerType.GetMethods().FirstOrDefault(m =>
            {
                if (!m.Name.Equals(methodName, StringComparison.OrdinalIgnoreCase)) return false;
                if (httpMethod == "GET" && m.GetCustomAttribute<GetAttribute>() == null) return false;
                if (httpMethod == "POST" && m.GetCustomAttribute<PostAttribute>() == null) return false;
                return true;
            });

            if (method == null) return null;

            return new ResolvedRoute { ControllerType = controllerType, Method = method };
        }
    }
}