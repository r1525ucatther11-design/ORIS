using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MiniHttpServer.Framework.Results
{
    public class HtmlResult : IHttpResult
    {
        private readonly string _html;
        private readonly int _statusCode;

        public HtmlResult(string html, int statusCode = 200)
        {
            _html = html;
            _statusCode = statusCode;
        }

        public (byte[] Body, string ContentType, int StatusCode) Build()
        {
            return (Encoding.UTF8.GetBytes(_html), "text/html; charset=utf-8", _statusCode);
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