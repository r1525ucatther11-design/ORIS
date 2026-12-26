using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Results
{
    public class PageResult : IHttpResult
    {
        private readonly string _templatePath;
        private readonly object _model;
        private readonly IHtmlTemplateRenderer _renderer;

        public PageResult(string templatePath, object model, IHtmlTemplateRenderer renderer)
        {
            _templatePath = templatePath;
            _model = model;
            _renderer = renderer;
        }

        public (byte[] Body, string ContentType, int StatusCode) Build()
        {
            string fullPath = Path.Combine(AppContext.BaseDirectory, "Templates", _templatePath);
            string html = _renderer.RenderFromFile(fullPath, _model);
            return (Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", 200);
        }

        public async Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default)
        {
            var (body, contentType, statusCode) = Build();
            response.StatusCode = statusCode;
            response.ContentType = contentType;
            response.ContentLength64 = body.Length;
            response.Headers["Server"] = "MiniHttpServer/1.0";
            await response.OutputStream.WriteAsync(body, 0, body.Length, cancellationToken);
        }
    }
}