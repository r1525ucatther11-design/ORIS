using System;
using System.Reflection;
using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer
{
    class Program
    {
        static void Main(string[] args)
        {
            var server = new HttpServer();
            var staticFilesHandler = new StaticFilesHandler();
            
            var sessionService = new UserSessionService();
            var controllersHandler = new ControllersHandler(Assembly.GetExecutingAssembly(), sessionService);
            
            var notFoundHandler = new NotFoundHandler();

            staticFilesHandler.SetNext(controllersHandler);
            controllersHandler.SetNext(notFoundHandler);

            server.SetHandler(staticFilesHandler);
            server.Start();

            while (true)
            {
                string? cmd = Console.ReadLine();
                if (cmd?.Trim().ToLower() == "stop")
                {
                    server.Stop();
                    break;
                }
            }
        }
    }
}