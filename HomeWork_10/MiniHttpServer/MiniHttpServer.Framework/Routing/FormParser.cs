using System;
using System.Collections.Generic;

namespace MiniHttpServer.Framework.Routing
{
    public static class FormParser
    {
        public static Dictionary<string, string> Parse(string body)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(body)) return result;
            foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=', 2);
                if (kv.Length == 2)
                    result[kv[0]] = Uri.UnescapeDataString(kv[1].Replace('+', ' '));
                else if (kv.Length == 1)
                    result[kv[0]] = "";
            }
            return result;
        }
    }
}