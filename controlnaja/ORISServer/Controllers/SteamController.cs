using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using MyServer.Framework.Attributes;

namespace MyServer.Controllers;

[HttpController("steam")]
public class SteamController
{
    // === ВПИШИ СВОИ ДАННЫЕ ===
    private const string FromEmail = "somemail@gmail.com";
    private const string FromName = "Steam Workshop";
    private const string FromPassword = "your_app_password_here";   // App Password от Gmail
    // ==========================

    [Get("send")]
    public string Send(string to, string hero)
    {
        if (string.IsNullOrWhiteSpace(hero))
            return "Укажите героя (параметр hero)";

        if (string.IsNullOrWhiteSpace(to))
            return "Укажите email получателя (параметр to)";

        try
        {
            var items = GetWorkshopItems(hero, 15);
            if (items.Count == 0)
                return $"Не найдено карточек мастерской для героя '{hero}'";

            string body = BuildEmailBody(hero, items);
            SendEmail(to, $"Workshop: {hero} ({items.Count} items)", body);

            return $"Письмо отправлено на {to}. Найдено карточек: {items.Count}";
        }
        catch (Exception ex)
        {
            return $"Ошибка: {ex.Message}\n{ex.InnerException?.Message}";
        }
    }

    private static List<WorkshopItem> GetWorkshopItems(string hero, int count)
    {
        var items = new List<WorkshopItem>();
        var seen = new HashSet<string>();

        string url = $"https://steamcommunity.com/workshop/browse/?appid=570&browsesort=mostrecent&section=mtxitems&requiredtags[]={Uri.EscapeDataString(hero)}&numperpage=30";

        var web = new HtmlWeb { UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36" };
        var doc = web.Load(url);

        var links = doc.DocumentNode.SelectNodes("//a[contains(@href, '/sharedfiles/filedetails/?id=')]");
        if (links == null) return items;

        foreach (var link in links)
        {
            if (items.Count >= count) break;

            var m = Regex.Match(link.GetAttributeValue("href", ""), @"id=(\d+)");
            if (!m.Success || !seen.Add(m.Groups[1].Value)) continue;

            string id = m.Groups[1].Value;
            var item = ParseItemPage(id);
            if (item != null)
                items.Add(item);
        }

        return items;
    }

    private static WorkshopItem? ParseItemPage(string id)
    {
        try
        {
            string url = $"https://steamcommunity.com/sharedfiles/filedetails/?id={id}";
            var web = new HtmlWeb { UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36" };
            var doc = web.Load(url);

            // Название
            string title = doc.DocumentNode.SelectSingleNode("//div[contains(@class,'workshopItemTitle')]")?.InnerText.Trim()
                           ?? "Без названия";

            // Картинка
            string image = doc.DocumentNode.SelectSingleNode("//img[@id='previewImageMain']")?.GetAttributeValue("src", "")
                           ?? doc.DocumentNode.SelectSingleNode("//img[contains(@class,'workshopItemPreviewImageMain')]")?.GetAttributeValue("src", "")
                           ?? "";

            // Описание
            string description = doc.DocumentNode.SelectSingleNode("//div[@id='highlightContent']")?.InnerText.Trim()
                                 ?? "Описание отсутствует";
            description = WebUtility.HtmlDecode(description);

            // Теги (Heroes, Slots, Non Hero, Utility, Tags)
            var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var tagNodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'workshopTags')]");
            if (tagNodes != null)
            {
                foreach (var node in tagNodes)
                {
                    var titleNode = node.SelectSingleNode(".//span[contains(@class,'workshopTagsTitle')]");
                    var valueNode = node.SelectSingleNode(".//a");
                    if (titleNode != null && valueNode != null)
                    {
                        string key = titleNode.InnerText.Replace(":", "").Replace("&nbsp;", "").Trim();
                        string value = valueNode.InnerText.Trim();
                        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value))
                            tags[key] = value;
                    }
                }
            }

            return new WorkshopItem
            {
                Id = id,
                Title = title,
                ImageUrl = image,
                Description = description,
                Url = url,
                Heroes = tags.GetValueOrDefault("Heroes", "-"),
                Slots = tags.GetValueOrDefault("Slots", "-"),
                NonHero = tags.GetValueOrDefault("Non Hero", "-"),
                Utility = tags.GetValueOrDefault("Utility", "-"),
                Tags = tags.GetValueOrDefault("Tags", tags.GetValueOrDefault("Метки", "-"))
            };
        }
        catch
        {
            return null;
        }
    }

    private static string BuildEmailBody(string hero, List<WorkshopItem> items)
    {
        var sb = new StringBuilder();
        sb.Append($@"
<html>
<body style='margin:0;padding:0;background:#1b2838;font-family:Arial,Helvetica,sans-serif;'>
<div style='max-width:680px;margin:20px auto;background:#2a475e;border-radius:8px;overflow:hidden;color:#c6d4df;'>
    <div style='background:#1b2838;padding:16px 20px;border-bottom:1px solid #000;'>
        <h2 style='margin:0;color:#66c0f4;font-size:20px;'>Workshop items — {WebUtility.HtmlEncode(hero)}</h2>
        <div style='color:#8f98a0;font-size:13px;margin-top:4px;'>Найдено {items.Count} карточек</div>
    </div>
");

        foreach (var item in items)
        {
            sb.Append($@"
    <div style='padding:16px 20px;border-bottom:1px solid #1b2838;'>
        <table width='100%' cellpadding='0' cellspacing='0'>
            <tr>
                <td width='180' style='vertical-align:top;padding-right:16px;'>
                    {(string.IsNullOrEmpty(item.ImageUrl) ? "" : $"<a href='{item.Url}'><img src='{item.ImageUrl}' width='160' style='border-radius:4px;display:block;' /></a>")}
                </td>
                <td style='vertical-align:top;'>
                    <h3 style='margin:0 0 10px 0;font-size:16px;'>
                        <a href='{item.Url}' style='color:#66c0f4;text-decoration:none;'>{WebUtility.HtmlEncode(item.Title)}</a>
                    </h3>
                    <div style='font-size:13px;line-height:1.5;color:#acb2b8;margin-bottom:10px;'>
                        {WebUtility.HtmlEncode(item.Description)}
                    </div>
                    <div style='font-size:12px;line-height:1.6;'>
                        <div><span style='color:#8f98a0;'>Heroes:</span> <b style='color:#fff;'>{WebUtility.HtmlEncode(item.Heroes)}</b></div>
                        <div><span style='color:#8f98a0;'>Slots:</span> <b style='color:#fff;'>{WebUtility.HtmlEncode(item.Slots)}</b></div>
                        <div><span style='color:#8f98a0;'>Non Hero:</span> <b style='color:#fff;'>{WebUtility.HtmlEncode(item.NonHero)}</b></div>
                        <div><span style='color:#8f98a0;'>Utility:</span> <b style='color:#fff;'>{WebUtility.HtmlEncode(item.Utility)}</b></div>
                        <div><span style='color:#8f98a0;'>Метки:</span> <b style='color:#fff;'>{WebUtility.HtmlEncode(item.Tags)}</b></div>
                    </div>
                </td>
            </tr>
        </table>
    </div>");
        }

        sb.Append("</div></body></html>");
        return sb.ToString();
    }

    private static void SendEmail(string to, string subject, string htmlBody)
    {
        var from = new MailAddress(FromEmail, FromName);
        var message = new MailMessage(from, new MailAddress(to))
        {
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };

        using var smtp = new SmtpClient("smtp.gmail.com", 587)
        {
            Credentials = new NetworkCredential(FromEmail, FromPassword),
            EnableSsl = true,
            UseDefaultCredentials = false,
            Timeout = 30000
        };

        smtp.Send(message);
    }

    private class WorkshopItem
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public string Description { get; set; } = "";
        public string Url { get; set; } = "";
        public string Heroes { get; set; } = "-";
        public string Slots { get; set; } = "-";
        public string NonHero { get; set; } = "-";
        public string Utility { get; set; } = "-";
        public string Tags { get; set; } = "-";
    }
}
