using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using NewsMetro.Models;

namespace NewsMetro.Services
{
    public sealed class NewsService
    {
        private static readonly HttpClient Client = CreateClient();
        private static readonly Regex HtmlTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex ImgSrcRegex = new Regex("<img[^>]+src\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex MultiSpaceRegex = new Regex("\\s+", RegexOptions.Compiled);

        private static HttpClient CreateClient()
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(12);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("NewsMetro/1.0 (+Windows10Mobile)");
            return client;
        }

        public async Task<List<NewsArticle>> FetchChannelAsync(NewsChannel channel, List<FeedSource> customFeeds)
        {
            var sources = new List<FeedSource>(channel.Sources);
            if (customFeeds != null)
            {
                foreach (var cf in customFeeds)
                {
                    if (string.Equals(cf.ChannelId, channel.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        sources.Add(cf);
                    }
                }
            }

            var tasks = sources.Select(s => FetchSourceSafeAsync(s)).ToArray();
            var batches = await Task.WhenAll(tasks);

            var merged = new List<NewsArticle>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var batch in batches)
            {
                foreach (var article in batch)
                {
                    var key = NormalizeTitle(article.Title);
                    if (string.IsNullOrEmpty(key) || seen.Contains(key)) continue;
                    seen.Add(key);
                    merged.Add(article);
                }
            }

            merged.Sort((a, b) => b.PublishedAt.CompareTo(a.PublishedAt));
            if (merged.Count > 60)
            {
                merged.RemoveRange(60, merged.Count - 60);
            }
            return merged;
        }

        private async Task<List<NewsArticle>> FetchSourceSafeAsync(FeedSource source)
        {
            var results = new List<NewsArticle>();
            if (source == null || string.IsNullOrWhiteSpace(source.Url)) return results;
            try
            {
                using (var response = await Client.GetAsync(source.Url))
                {
                    if (!response.IsSuccessStatusCode) return results;
                    var bytes = await response.Content.ReadAsByteArrayAsync();
                    var xml = System.Text.Encoding.UTF8.GetString(bytes);
                    results = ParseFeedXml(xml, source);
                }
            }
            catch
            {
            }
            return results;
        }

        private static List<NewsArticle> ParseFeedXml(string xml, FeedSource source)
        {
            var articles = new List<NewsArticle>();
            if (string.IsNullOrWhiteSpace(xml)) return articles;

            XDocument doc;
            try
            {
                doc = XDocument.Parse(xml.TrimStart('\uFEFF', ' ', '\t', '\r', '\n'));
            }
            catch
            {
                return articles;
            }

            var root = doc.Root;
            if (root == null) return articles;

            var items = root.Descendants().Where(e => e.Name.LocalName == "item").Take(25).ToList();
            if (items.Count > 0)
            {
                foreach (var item in items)
                {
                    var title = CleanText(GetElementValue(item, "title"));
                    var link = GetElementValue(item, "link").Trim();
                    var rawDesc = GetElementValue(item, "description");
                    var summary = CleanText(rawDesc);
                    if (summary.Length > 140) summary = summary.Substring(0, 140) + "…";
                    var img = ExtractImageUrl(item, rawDesc);
                    var dateStr = GetElementValue(item, "pubDate");
                    if (string.IsNullOrEmpty(dateStr)) dateStr = GetElementValue(item, "date");
                    DateTimeOffset dt;
                    DateTimeOffset.TryParse(dateStr, out dt);

                    if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link)) continue;
                    articles.Add(new NewsArticle
                    {
                        Id = link,
                        Title = title,
                        Summary = summary,
                        Link = link,
                        ImageUrl = img,
                        SourceName = source.Name,
                        SourceColorHex = source.BadgeColorHex,
                        ChannelId = source.ChannelId,
                        PublishedAt = dt
                    });
                }
                return articles;
            }

            // Atom feed
            var entries = root.Descendants().Where(e => e.Name.LocalName == "entry").Take(25).ToList();
            foreach (var entry in entries)
            {
                var title = CleanText(GetElementValue(entry, "title"));
                var linkEl = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "link" && (e.Attribute("rel") == null || e.Attribute("rel").Value == "alternate"));
                var link = linkEl != null && linkEl.Attribute("href") != null ? linkEl.Attribute("href").Value.Trim() : string.Empty;
                var rawSummary = GetElementValue(entry, "summary");
                if (string.IsNullOrEmpty(rawSummary)) rawSummary = GetElementValue(entry, "content");
                var summary = CleanText(rawSummary);
                if (summary.Length > 140) summary = summary.Substring(0, 140) + "…";
                var img = ExtractImageUrl(entry, rawSummary);
                var dateStr = GetElementValue(entry, "published");
                if (string.IsNullOrEmpty(dateStr)) dateStr = GetElementValue(entry, "updated");
                DateTimeOffset dt;
                DateTimeOffset.TryParse(dateStr, out dt);

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link)) continue;
                articles.Add(new NewsArticle
                {
                    Id = link,
                    Title = title,
                    Summary = summary,
                    Link = link,
                    ImageUrl = img,
                    SourceName = source.Name,
                    SourceColorHex = source.BadgeColorHex,
                    ChannelId = source.ChannelId,
                    PublishedAt = dt
                });
            }
            return articles;
        }

        private static string GetElementValue(XElement parent, string localName)
        {
            var el = parent.Elements().FirstOrDefault(e => e.Name.LocalName == localName);
            return el != null ? el.Value : string.Empty;
        }

        private static string ExtractImageUrl(XElement item, string rawHtml)
        {
            var media = item.Elements().FirstOrDefault(e => e.Name.LocalName == "thumbnail" || e.Name.LocalName == "content");
            if (media != null && media.Attribute("url") != null)
            {
                var u = media.Attribute("url").Value;
                if (IsHttpUrl(u)) return u;
            }

            var enc = item.Elements().FirstOrDefault(e => e.Name.LocalName == "enclosure");
            if (enc != null && enc.Attribute("url") != null)
            {
                var typeAttr = enc.Attribute("type");
                var u = enc.Attribute("url").Value;
                if ((typeAttr == null || typeAttr.Value.StartsWith("image", StringComparison.OrdinalIgnoreCase)) && IsHttpUrl(u))
                {
                    return u;
                }
            }

            if (!string.IsNullOrEmpty(rawHtml))
            {
                var m = ImgSrcRegex.Match(rawHtml);
                if (m.Success && IsHttpUrl(m.Groups[1].Value))
                {
                    return WebUtility.HtmlDecode(m.Groups[1].Value);
                }
            }
            return string.Empty;
        }

        private static bool IsHttpUrl(string url)
        {
            return !string.IsNullOrWhiteSpace(url) &&
                   (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    url.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
        }

        private static string CleanText(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            var decoded = WebUtility.HtmlDecode(input);
            var stripped = HtmlTagRegex.Replace(decoded, " ");
            decoded = WebUtility.HtmlDecode(stripped);
            return MultiSpaceRegex.Replace(decoded, " ").Trim();
        }

        private static string NormalizeTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return string.Empty;
            return MultiSpaceRegex.Replace(title.Trim(), string.Empty);
        }
    }
}
