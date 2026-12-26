using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MiniHttpServer.Framework.Results
{
    public class JsonResult : IHttpResult
    {
        private readonly object _data;
        private readonly int _statusCode;

        public JsonResult(object data, int statusCode = 200)
        {
            _data = data;
            _statusCode = statusCode;
        }

        public (byte[] Body, string ContentType, int StatusCode) Build()
        {
            return (JsonSerializer.SerializeToUtf8Bytes(_data), "application/json; charset=utf-8", _statusCode);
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