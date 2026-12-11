using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Net;
using System.Net.Http;

[TestClass]
public class ServerTests
{
    [TestMethod]
    public void Server_RespondsWith200()
    {
        var client = new HttpClient();
        try
        {
            var response = client.GetAsync("http://localhost:8080/").Result;
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }
        catch (AggregateException)
        {
            Assert.Inconclusive("Сервер не запущен. Запустите проект (dotnet run) перед тестами.");
        }
    }

    [TestMethod]
    public void Server_Returns404ForUnknownPage()
    {
        var client = new HttpClient();
        try
        {
            var response = client.GetAsync("http://localhost:8080/unknown-page-123").Result;
            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        }
        catch (AggregateException)
        {
            Assert.Inconclusive("Сервер не запущен. Запустите проект (dotnet run) перед тестами.");
        }
    }
}