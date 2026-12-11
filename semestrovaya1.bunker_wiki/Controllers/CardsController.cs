
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.IO;

public class CardsController : IController
{
    public bool CanHandle(string url, string method)
    {
        string path = url.Split('?')[0];

        return method == "GET" &&
               (path == "/cards" ||
                path == "/card" ||
                path == "/api/search");
    }

    public void Handle(HttpListenerContext context)
    {
        var req = context.Request;
        var res = context.Response;
        string url = req.Url.AbsolutePath;

        if (url == "/card")
        {
            if (!int.TryParse(req.QueryString["id"], out int id))
            {
                SendErrorPage(res);
                return;
            }

            var db = new DatabaseContext();

            var card = db.GetAllCards()
                         .FirstOrDefault(c => c.Id == id);

            if (card == null)
            {
                SendErrorPage(res);
                return;
            }

            string title = System.Web.HttpUtility.HtmlEncode(card.Title);
            string category = System.Web.HttpUtility.HtmlEncode(card.Category);
            string description = card.Description ?? "";

            string html = File.ReadAllText("Templates/card-detail.html");

            html = html.Replace("{title}", title);
            html = html.Replace("{category}", category);
            html = html.Replace("{description}", description);

            SendHtml(res, html, 200);
            return;
        }

        if (url == "/api/search")
        {
            string query = System.Web.HttpUtility
                .UrlDecode(req.QueryString["q"] ?? "").ToLower();

            var db = new DatabaseContext();

            var results = db.GetAllCards()
                .Where(c => (c.Title ?? "").ToLower().Contains(query))
                .ToList();

            StringBuilder htmlBuilder = new StringBuilder();

            if (results.Count == 0)
            {
                htmlBuilder.Append(
                    "<div style='padding: 20px; color: #8b949e;'>Ничего не найдено.</div>"
                );
            }
            else
            {
                var grouped = results.GroupBy(c => c.Category);

                foreach (var group in grouped)
                {
                    string categoryName =
                        System.Web.HttpUtility.HtmlEncode(group.Key);

                    htmlBuilder.Append(
                        $"<h2 class='category-header'>{categoryName}</h2>"
                    );

                    htmlBuilder.Append("<div class='cards-grid'>");

                    foreach (var card in group)
                    {
                        htmlBuilder.Append(GetCardHtml(card));
                    }

                    htmlBuilder.Append("</div>");
                }
            }

            SendHtml(res, htmlBuilder.ToString(), 200);
            return;
        }

        var database = new DatabaseContext();

        var allCards = database.GetAllCards();

        var sortedCards = allCards
            .OrderBy(c =>
                c.Category == "Профессия" ? 1 :
                c.Category == "Биология" ? 2 :
                c.Category == "Здоровье" ? 3 :
                c.Category == "Хобби" ? 4 :
                c.Category == "Багаж" ? 5 :
                c.Category == "Факты" ? 6 :
                c.Category == "Особые условия" ? 7 :
                c.Category == "Бункер" ? 8 :
                c.Category == "Катастрофа" ? 9 :
                c.Category == "Угроза" ? 10 : 11
            )
            .ThenBy(c => c.Title)
            .ToList();

        StringBuilder cardsBuilder = new StringBuilder();

        string currentCategory = "";

        foreach (var card in sortedCards)
        {
            if (card.Category != currentCategory)
            {
                if (currentCategory != "")
                {
                    cardsBuilder.Append("</div>");
                }

                string categoryId =
                    System.Web.HttpUtility.HtmlAttributeEncode(card.Category);

                string categoryName =
                    System.Web.HttpUtility.HtmlEncode(card.Category);

                cardsBuilder.Append(
                    $"<h2 class='category-header' id='{categoryId}'>{categoryName}</h2>"
                );

                cardsBuilder.Append("<div class='cards-grid'>");

                currentCategory = card.Category;
            }

            cardsBuilder.Append(GetCardHtml(card));
        }

        if (currentCategory != "")
        {
            cardsBuilder.Append("</div>");
        }

        var model = new PageModel
        {
            Count = allCards.Count,
            RenderedCards = cardsBuilder.ToString()
        };

        var renderer = new HtmlTemplateRenderer();

        string pageHtml = renderer.RenderFromFile(
            "Templates/cards.html",
            model
        );

        SendHtml(res, pageHtml, 200);
    }

    private void SendErrorPage(HttpListenerResponse res)
    {
        string errorHtml = File.ReadAllText("Templates/404.html");
        SendHtml(res, errorHtml, 404);
    }

    private void SendHtml(HttpListenerResponse res, string html, int statusCode)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(html);

        res.StatusCode = statusCode;
        res.ContentType = "text/html; charset=utf-8";
        res.ContentEncoding = Encoding.UTF8;
        res.OutputStream.Write(buffer, 0, buffer.Length);
        res.OutputStream.Close();
    }

    private string GetCardHtml(Card card)
    {
        string bgImage = "";

        switch (card.Category)
        {
            case "Профессия":
                bgImage = "https://i.postimg.cc/bv05DyBK/PROFESSII.png";
                break;

            case "Биология":
                bgImage = "https://i.postimg.cc/mkWhdSwV/BIOLOGIA.png";
                break;

            case "Здоровье":
                bgImage = "https://i.postimg.cc/Xq6X2g8s/ZDOROV_E.png";
                break;

            case "Хобби":
                bgImage = "https://i.postimg.cc/L5k5GZCT/HOBBI.png";
                break;

            case "Багаж":
                bgImage = "https://i.postimg.cc/mkWhdSw8/BAGAZ.png";
                break;

            case "Факты":
                bgImage = "https://i.postimg.cc/6qVqFGjL/FAKTY.png";
                break;

            case "Особые условия":
                bgImage = "https://i.postimg.cc/Bb5bR1Yx/OSOBYE-USLOVIA.png";
                break;

            case "Бункер":
                bgImage = "https://i.postimg.cc/3NQWLZB1/BUNKER1.png";
                break;

            case "Катастрофа":
                bgImage = "https://i.postimg.cc/Hn0nF7Zw/katastrofa.png";
                break;

            case "Угроза":
                bgImage = "https://i.postimg.cc/Vv9v2bG9/UGROZA.png";
                break;

            default:
                bgImage = "https://i.postimg.cc/6qVqFGjL/FAKTY.png";
                break;
        }

        string title =
            System.Web.HttpUtility.HtmlEncode(card.Title);

        string category =
            System.Web.HttpUtility.HtmlEncode(card.Category);

        string description = card.Description ?? "";

        return $@"
        <a href='/card?id={card.Id}' class='game-card'>
            <div class='card-bg'
                 style='background-image: url(""{bgImage}"");'>
            </div>

            <div class='card-overlay'></div>

            <div class='card-content'>
                <span class='card-cat'>{category}</span>
                <div class='card-title'>{title}</div>
                <div class='card-desc'>{description}</div>
            </div>
        </a>";
    }
}
