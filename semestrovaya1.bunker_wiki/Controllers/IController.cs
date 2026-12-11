using System.Net;

public interface IController
{
    bool CanHandle(string url, string method); //да нет
    void Handle(HttpListenerContext context);
}