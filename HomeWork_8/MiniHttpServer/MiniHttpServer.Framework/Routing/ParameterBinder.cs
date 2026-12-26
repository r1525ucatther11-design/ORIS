using System;
using System.Collections.Generic;
using System.Reflection;

namespace MiniHttpServer.Framework.Routing
{
    public static class ParameterBinder
    {
        public static object?[] Bind(ParameterInfo[] parameters, string httpMethod, string? queryValue, Dictionary<string, string> formData, Func<string, string?> getQuery)
        {
            object?[] args = new object?[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                var p = parameters[i];
                string? val = null;

                if (httpMethod == "GET")
                    val = getQuery(p.Name ?? "");
                else if (httpMethod == "POST")
                    val = formData.TryGetValue(p.Name ?? "", out var v) ? v : null;

                if (val != null)
                {
                    try { args[i] = Convert.ChangeType(val, p.ParameterType); }
                    catch { args[i] = p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null; }
                }
                else
                {
                    args[i] = p.HasDefaultValue
                        ? p.DefaultValue
                        : (p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null);
                }
            }
            return args;
        }
    }
}