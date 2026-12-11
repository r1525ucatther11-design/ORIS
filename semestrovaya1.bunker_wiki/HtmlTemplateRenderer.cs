using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

public class HtmlTemplateRenderer
{
    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        string result = htmlTemplate;
        result = ProcessForeach(result, dataModel);
        result = ProcessIfElse(result, dataModel);
        result = ProcessVariables(result, dataModel);
        return result;
    }

    private string ProcessForeach(string template, object dataModel)
    {
        string pattern = @"\$foreach\s*\(\s*(\w+)\s+in\s+([\w\.]+)\s*\)([\s\S]*?)\$endfor";
        return Regex.Replace(template, pattern, (match) =>
        {
            string itemName = match.Groups[1].Value;
            string listName = match.Groups[2].Value;
            string innerHtml = match.Groups[3].Value;

            object listObj = GetValue(dataModel, listName);
            if (listObj is IEnumerable list)
            {
                string resultHtml = "";
                foreach (var item in list)
                {
                    var loopContext = new LoopContext { ItemName = itemName, Item = item, Root = dataModel };
                    
                    string tempHtml = ProcessIfElse(innerHtml, loopContext);
                    tempHtml = ProcessVariables(tempHtml, loopContext);
                    
                    resultHtml += tempHtml;
                }
                return resultHtml;
            }
            return match.Value;
        });
    }

    private string ProcessIfElse(string template, object dataModel)
    {
        string pattern = @"\$if\s*\(([^)]+)\)([\s\S]*?)(?:\$else([\s\S]*?))?\$endif";
        return Regex.Replace(template, pattern, (match) =>
        {
            string condition = match.Groups[1].Value.Trim();
            string trueBlock = match.Groups[2].Value;
            string falseBlock = match.Groups[3].Success ? match.Groups[3].Value : "";
            bool isTrue = CheckCondition(condition, dataModel);
            return isTrue ? trueBlock : falseBlock;
        });
    }

    private bool CheckCondition(string condition, object dataModel)
    {
        condition = condition.Trim();

        if (condition.Contains("!="))
        {
            var parts = condition.Split(new[] { "!=" }, 2, StringSplitOptions.None);
            var val1 = ResolveValue(parts[0].Trim(), dataModel);
            var val2 = ResolveValue(parts[1].Trim(), dataModel);
            return (val1?.ToString() ?? "") != (val2?.ToString() ?? "");
        }

        if (condition.Contains("=="))
        {
            var parts = condition.Split(new[] { "==" }, 2, StringSplitOptions.None);
            var val1 = ResolveValue(parts[0].Trim(), dataModel);
            var val2 = ResolveValue(parts[1].Trim(), dataModel);
            
            if (val1 is bool b) return b == (val2?.ToString()?.ToLower() == "true");
            return (val1?.ToString() ?? "") == (val2?.ToString() ?? "");
        }

        object directValue = GetValue(dataModel, condition);
        if (directValue is bool boolVal) return boolVal;
        return false;
    }

    private string ProcessVariables(string template, object dataModel)
    {
        string pattern = @"\$\{([^\}]+)\}";
        return Regex.Replace(template, pattern, (match) =>
        {
            string path = match.Groups[1].Value.Trim();
            object value = ResolveValue(path, dataModel);
            return value != null ? value.ToString() : match.Value;
        });
    }

    private object ResolveValue(string path, object dataModel)
    {
        if (dataModel is LoopContext loopContext)
        {
            if (path.StartsWith(loopContext.ItemName + "."))
            {
                return GetValue(loopContext.Item, path.Substring(loopContext.ItemName.Length + 1));
            }
            if (path == loopContext.ItemName)
            {
                return loopContext.Item;
            }
            return GetValue(loopContext.Root, path);
        }
        return GetValue(dataModel, path);
    }

    private object GetValue(object obj, string path)
    {
        if (obj == null) return null;
        
        if (path.StartsWith("\"") && path.EndsWith("\""))
            return path.Trim('"');

        string[] parts = path.Split('.');
        object current = obj;
        foreach (string part in parts)
        {
            if (current == null) return null;
            PropertyInfo prop = current.GetType().GetProperty(part, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop == null) return null;
            current = prop.GetValue(current, null);
        }
        return current;
    }

    public string RenderFromFile(string filePath, object dataModel)
    {
        if (!File.Exists(filePath)) return "Файл не найден: " + filePath;
        return RenderFromString(File.ReadAllText(filePath), dataModel);
    }

    private class LoopContext
    {
        public string ItemName { get; set; } = "";
        public object Item { get; set; } = null!;
        public object Root { get; set; } = null!;
    }
}