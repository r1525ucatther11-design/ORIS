using System.Collections;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace MiniHttpServer.HtmlTemplating
{
    public class HtmlTemplateRenderer : IHtmlTemplateRenderer
    {
        public string RenderFromString(string htmlTemplate, object dataModel)
        {
            if (htmlTemplate == null) throw new ArgumentNullException(nameof(htmlTemplate));
            string result = ProcessBlocks(htmlTemplate, dataModel);
            result = ProcessVariables(result, dataModel);
            return result;
        }

        public string RenderFromFile(string filePath, object dataModel)
        {
            string template = File.ReadAllText(filePath);
            return RenderFromString(template, dataModel);
        }

        public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
        {
            string result = RenderFromFile(inputFilePath, dataModel);
            File.WriteAllText(outputFilePath, result);
            return result;
        }

        private string ProcessBlocks(string html, object model)
        {
            html = ProcessForeach(html, model);
            html = ProcessIf(html, model);
            return html;
        }

        private string ProcessForeach(string html, object model)
        {
            string pattern = @"\$foreach\s*\(\s*(?:var\s+)?([a-zA-Z0-9_]+)\s+in\s+([a-zA-Z0-9_.]+)\s*\)";
            int index = 0;
            while (true)
            {
                Match start = Regex.Match(html.Substring(index), pattern);
                if (!start.Success) break;
                int openStart = index + start.Index;
                int contentStart = openStart + start.Length;
                int depth = 1;
                int pos = contentStart;
                int endStart = -1;
                int endLength = 0;
                while (pos < html.Length)
                {
                    Match nextOpen = Regex.Match(html.Substring(pos), pattern);
                    Match nextClose = Regex.Match(html.Substring(pos), @"\$end(?:for|foreach)");
                    if (!nextClose.Success) break;
                    int openAbs = nextOpen.Success ? pos + nextOpen.Index : int.MaxValue;
                    int closeAbs = pos + nextClose.Index;
                    if (openAbs < closeAbs)
                    {
                        depth++;
                        pos = openAbs + nextOpen.Length;
                    }
                    else
                    {
                        depth--;
                        if (depth == 0)
                        {
                            endStart = closeAbs;
                            endLength = nextClose.Length;
                            break;
                        }
                        pos = closeAbs + nextClose.Length;
                    }
                }
                if (endStart < 0) break;
                string itemName = start.Groups[1].Value.Trim();
                string collectionName = start.Groups[2].Value.Trim();
                string content = html.Substring(contentStart, endStart - contentStart);
                string replacement = RenderForeachBlock(content, itemName, collectionName, model);
                html = html.Substring(0, openStart) + replacement + html.Substring(endStart + endLength);
                index = openStart + replacement.Length;
            }
            return html;
        }

        private string RenderForeachBlock(string content, string itemName, string collectionName, object model)
        {
            object? collection = GetPropertyValue(model, collectionName);
            if (collection is not IEnumerable enumerable) return "";
            StringBuilder sb = new();
            foreach (var item in enumerable)
            {
                if (item == null) continue;
                string itemHtml = content;
                itemHtml = Regex.Replace(itemHtml, @"(\$foreach\s*\(\s*(?:var\s+)?\w+\s+in\s+)" + Regex.Escape(itemName) + @"\.", "$1");
                itemHtml = ProcessBlocks(itemHtml, item);
                itemHtml = Regex.Replace(itemHtml, @"\$\{([^}]+)\}", m =>
                {
                    string path = m.Groups[1].Value;
                    if (path == itemName)
                        return System.Net.WebUtility.HtmlEncode(item?.ToString() ?? "");
                    if (path.StartsWith(itemName + "."))
                        path = path.Substring(itemName.Length + 1);
                    object? val = GetPropertyValue(item, path);
                    return System.Net.WebUtility.HtmlEncode(val?.ToString() ?? "");
                });
                sb.Append(itemHtml);
            }
            return sb.ToString();
        }

        private string ProcessIf(string html, object model)
        {
            string pattern = @"\$if\s*\(\s*([^)]+)\s*\)";
            int index = 0;
            while (true)
            {
                Match start = Regex.Match(html.Substring(index), pattern);
                if (!start.Success) break;
                int openStart = index + start.Index;
                int contentStart = openStart + start.Length;
                int depth = 1;
                int pos = contentStart;
                int elseStart = -1;
                int elseLength = 0;
                int endStart = -1;
                int endLength = 0;
                while (pos < html.Length)
                {
                    Match nextOpen = Regex.Match(html.Substring(pos), pattern);
                    Match nextElse = Regex.Match(html.Substring(pos), @"\$else");
                    Match nextClose = Regex.Match(html.Substring(pos), @"\$endif");
                    int openAbs = nextOpen.Success ? pos + nextOpen.Index : int.MaxValue;
                    int elseAbs = nextElse.Success ? pos + nextElse.Index : int.MaxValue;
                    int closeAbs = nextClose.Success ? pos + nextClose.Index : int.MaxValue;
                    int min = Math.Min(openAbs, Math.Min(elseAbs, closeAbs));
                    if (min == int.MaxValue) break;
                    if (min == openAbs)
                    {
                        depth++;
                        pos = openAbs + nextOpen.Length;
                    }
                    else if (min == elseAbs && depth == 1)
                    {
                        elseStart = elseAbs;
                        elseLength = nextElse.Length;
                        pos = elseAbs + nextElse.Length;
                    }
                    else if (min == closeAbs)
                    {
                        depth--;
                        if (depth == 0)
                        {
                            endStart = closeAbs;
                            endLength = nextClose.Length;
                            break;
                        }
                        pos = closeAbs + nextClose.Length;
                    }
                    else
                    {
                        pos = min + 1;
                    }
                }
                if (endStart < 0) break;
                string condition = start.Groups[1].Value.Trim();
                string trueBlock = elseStart >= 0
                    ? html.Substring(contentStart, elseStart - contentStart)
                    : html.Substring(contentStart, endStart - contentStart);
                string falseBlock = elseStart >= 0
                    ? html.Substring(elseStart + elseLength, endStart - (elseStart + elseLength))
                    : "";
                bool cond = EvaluateCondition(model, condition);
                string replacement = cond
                    ? ProcessBlocks(trueBlock, model)
                    : ProcessBlocks(falseBlock, model);
                html = html.Substring(0, openStart) + replacement + html.Substring(endStart + endLength);
                index = openStart + replacement.Length;
            }
            return html;
        }

        private bool EvaluateCondition(object model, string condition)
        {
            condition = condition.Trim();
            if (condition.StartsWith("!"))
                return !GetBoolValue(model, condition.Substring(1).Trim());
            return GetBoolValue(model, condition);
        }

        private string ProcessVariables(string html, object model)
        {
            return Regex.Replace(html, @"\$\{([^}]+)\}", match =>
            {
                string path = match.Groups[1].Value;
                object? val = GetPropertyValue(model, path);
                return System.Net.WebUtility.HtmlEncode(val?.ToString() ?? "");
            });
        }

        private object? GetPropertyValue(object obj, string propertyPath)
        {
            object? current = obj;
            foreach (var part in propertyPath.Split('.'))
            {
                if (current == null) return null;
                var prop = current.GetType().GetProperty(part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop == null) return null;
                current = prop.GetValue(current);
            }
            return current;
        }

        private bool GetBoolValue(object obj, string property)
        {
            bool negate = false;
            if (property.StartsWith("!"))
            {
                negate = true;
                property = property.Substring(1).Trim();
            }
            var val = GetPropertyValue(obj, property);
            bool result = false;
            if (val is bool b) result = b;
            else if (val is string s) result = s.Equals("true", StringComparison.OrdinalIgnoreCase);
            return negate ? !result : result;
        }
    }
}