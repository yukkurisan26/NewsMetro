using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NewsMetro.Models;

namespace NewsMetro.Services
{
    public static class ArticleExtractor
    {
        private static readonly HttpClient Client = CreateClient();
        private static readonly Dictionary<string, string> OgImageCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static readonly Regex MetaTagRegex = new Regex("<meta\\b[^>]*>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex AttrContentRegex = new Regex("content\\s*=\\s*[\"']([^\"']+)[\"']", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ScriptStyleRegex = new Regex("<(script|style|noscript|svg|iframe|form|nav|header|footer|aside)\\b[^>]*>[\\s\\S]*?</\\1>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CommentRegex = new Regex("<!--[\\s\\S]*?-->", RegexOptions.Compiled);
        private static readonly Regex ArticleTagRegex = new Regex("<article\\b[^>]*>([\\s\\S]*?)</article>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex MainTagRegex = new Regex("<main\\b[^>]*>([\\s\\S]*?)</main>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex PTagRegex = new Regex("<p\\b[^>]*>([\\s\\S]*?)</p>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex BrTagRegex = new Regex("<br\\s*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex HtmlTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex SpaceRegex = new Regex("[ \\t\\r\\n]+", RegexOptions.Compiled);

        private static HttpClient CreateClient()
        {
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };
            var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(12);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows Phone 10.0; Android 6.0.1; Microsoft; Lumia 950) AppleWebKit/537.36 NewsMetro/1.1");
            return client;
        }

        public static async Task<string> FetchOgImageAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;
            if (url.IndexOf("news.google.com", StringComparison.OrdinalIgnoreCase) >= 0) return string.Empty;

            lock (OgImageCache)
            {
                string cached;
                if (OgImageCache.TryGetValue(url, out cached)) return cached;
            }

            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                using (var res = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead))
                {
                    if (!res.IsSuccessStatusCode) return CacheImage(url, string.Empty);
                    var bytes = await ReadUpToAsync(res.Content, 65536);
                    var html = DecodeHtml(bytes, res.Content.Headers.ContentType != null ? res.Content.Headers.ContentType.CharSet : null);
                    var img = ExtractMetaImage(html, url);
                    return CacheImage(url, img);
                }
            }
            catch
            {
                return CacheImage(url, string.Empty);
            }
        }

        public static async Task<ExtractedArticle> ExtractAsync(string url, string fallbackSummary, string fallbackImage)
        {
            var result = new ExtractedArticle
            {
                ImageUrl = fallbackImage ?? string.Empty,
                BodyText = fallbackSummary ?? string.Empty,
                IsPartial = true
            };

            if (string.IsNullOrWhiteSpace(url)) return result;

            try
            {
                using (var res = await Client.GetAsync(url))
                {
                    if (!res.IsSuccessStatusCode) return result;
                    var bytes = await res.Content.ReadAsByteArrayAsync();
                    var html = DecodeHtml(bytes, res.Content.Headers.ContentType != null ? res.Content.Headers.ContentType.CharSet : null);
                    if (string.IsNullOrWhiteSpace(html)) return result;

                    var metaImg = ExtractMetaImage(html, url);
                    if (!string.IsNullOrWhiteSpace(metaImg))
                    {
                        result.ImageUrl = metaImg;
                        CacheImage(url, metaImg);
                    }

                    var body = ExtractReadableBody(html);
                    if (!string.IsNullOrWhiteSpace(body) && body.Length >= 80)
                    {
                        result.BodyText = body;
                        result.IsPartial = false;
                    }
                    else
                    {
                        var metaDesc = ExtractMetaDescription(html);
                        if (!string.IsNullOrWhiteSpace(metaDesc) && metaDesc.Length > result.BodyText.Length)
                        {
                            result.BodyText = metaDesc;
                        }
                    }
                }
            }
            catch
            {
            }

            return result;
        }

        private static string CacheImage(string url, string img)
        {
            lock (OgImageCache)
            {
                if (OgImageCache.Count > 250) OgImageCache.Clear();
                OgImageCache[url] = img ?? string.Empty;
            }
            return img ?? string.Empty;
        }

        private static async Task<byte[]> ReadUpToAsync(HttpContent content, int maxBytes)
        {
            using (var stream = await content.ReadAsStreamAsync())
            {
                var buffer = new byte[maxBytes];
                int total = 0;
                while (total < maxBytes)
                {
                    int read = await stream.ReadAsync(buffer, total, Math.Min(8192, maxBytes - total));
                    if (read <= 0) break;
                    total += read;
                }
                var trimmed = new byte[total];
                Array.Copy(buffer, trimmed, total);
                return trimmed;
            }
        }

        private static string DecodeHtml(byte[] bytes, string charset)
        {
            if (bytes == null || bytes.Length == 0) return string.Empty;
            try
            {
                if (!string.IsNullOrWhiteSpace(charset))
                {
                    return Encoding.GetEncoding(charset.Trim('"')).GetString(bytes);
                }
            }
            catch
            {
            }
            return Encoding.UTF8.GetString(bytes);
        }

        private static string ExtractMetaImage(string html, string baseUrl)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            foreach (Match m in MetaTagRegex.Matches(html))
            {
                var tag = m.Value;
                if (tag.IndexOf("og:image", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tag.IndexOf("twitter:image", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (tag.IndexOf("og:image:width", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tag.IndexOf("og:image:height", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tag.IndexOf("og:image:type", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tag.IndexOf("og:image:alt", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }
                    var cm = AttrContentRegex.Match(tag);
                    if (cm.Success)
                    {
                        var raw = WebUtility.HtmlDecode(cm.Groups[1].Value.Trim());
                        var abs = ResolveUrl(baseUrl, raw);
                        if (!string.IsNullOrEmpty(abs)) return abs;
                    }
                }
            }
            return string.Empty;
        }

        private static string ExtractMetaDescription(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            foreach (Match m in MetaTagRegex.Matches(html))
            {
                var tag = m.Value;
                if (tag.IndexOf("og:description", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tag.IndexOf("name=\"description\"", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var cm = AttrContentRegex.Match(tag);
                    if (cm.Success)
                    {
                        return CleanInlineText(cm.Groups[1].Value);
                    }
                }
            }
            return string.Empty;
        }

        private static string ExtractReadableBody(string html)
        {
            var cleaned = CommentRegex.Replace(html, string.Empty);
            cleaned = ScriptStyleRegex.Replace(cleaned, " ");

            string region = cleaned;
            var am = ArticleTagRegex.Match(cleaned);
            if (am.Success && am.Groups[1].Value.Length > 200)
            {
                region = am.Groups[1].Value;
            }
            else
            {
                var mm = MainTagRegex.Match(cleaned);
                if (mm.Success && mm.Groups[1].Value.Length > 200)
                {
                    region = mm.Groups[1].Value;
                }
            }

            var paragraphs = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match pm in PTagRegex.Matches(region))
            {
                var text = CleanInlineText(BrTagRegex.Replace(pm.Groups[1].Value, "\n"));
                if (text.Length < 18) continue;
                if (IsNoiseParagraph(text)) continue;
                if (seen.Contains(text)) continue;
                seen.Add(text);
                paragraphs.Add(text);
                if (paragraphs.Count >= 40) break;
            }

            return string.Join("\n\n", paragraphs);
        }

        private static bool IsNoiseParagraph(string text)
        {
            var lower = text.ToLowerInvariant();
            if (lower.Contains("copyright") || lower.Contains("all rights reserved")) return true;
            if (text.Contains("Cookie") && text.Contains("同意")) return true;
            if (text.Contains("無断転載") && text.Length < 60) return true;
            if (text.Contains("JavaScriptを有効")) return true;
            return false;
        }

        private static string CleanInlineText(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            var noTags = HtmlTagRegex.Replace(html, string.Empty);
            var decoded = WebUtility.HtmlDecode(noTags);
            decoded = SpaceRegex.Replace(decoded, " ").Trim();
            return decoded;
        }

        private static string ResolveUrl(string baseUrl, string candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate)) return string.Empty;
            if (candidate.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                candidate.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
            Uri baseUri;
            Uri resolved;
            if (Uri.TryCreate(baseUrl, UriKind.Absolute, out baseUri) &&
                Uri.TryCreate(baseUri, candidate, out resolved) &&
                (resolved.Scheme == "http" || resolved.Scheme == "https"))
            {
                return resolved.AbsoluteUri;
            }
            return string.Empty;
        }
    }
}
