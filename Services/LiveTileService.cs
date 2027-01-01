using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using NewsMetro.Models;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace NewsMetro.Services
{
    public static class LiveTileService
    {
        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;")
                    .Replace("'", "&apos;");
        }

        public static void UpdateFromArticles(IEnumerable<NewsArticle> articles)
        {
            if (articles == null) return;
            try
            {
                var updater = TileUpdateManager.CreateTileUpdaterForApplication();
                updater.EnableNotificationQueue(true);
                updater.Clear();

                var top = articles
                    .Where(a => !string.IsNullOrWhiteSpace(a.Title))
                    .OrderByDescending(a => !string.IsNullOrWhiteSpace(a.ImageUrl))
                    .Take(5)
                    .ToList();
                foreach (var a in top)
                {
                    var title = EscapeXml(a.Title);
                    var source = EscapeXml(string.IsNullOrWhiteSpace(a.SourceName) ? "NewsMetro" : a.SourceName);
                    var time = EscapeXml(a.PublishedDisplay);
                    var subtitle = string.IsNullOrEmpty(time) ? source : (source + " · " + time);

                    bool hasImage = !string.IsNullOrWhiteSpace(a.ImageUrl) &&
                        (a.ImageUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                         a.ImageUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
                    var img = hasImage ? EscapeXml(a.ImageUrl) : string.Empty;

                    string mediumBinding;
                    string wideBinding;
                    string largeBinding;

                    if (hasImage)
                    {
                        mediumBinding =
                            "<binding template=\"TileMedium\">" +
                            "<image placement=\"peek\" src=\"" + img + "\" />" +
                            "<text hint-style=\"captionSubtle\" hint-maxLines=\"1\">" + source + "</text>" +
                            "<text hint-style=\"caption\" hint-wrap=\"true\" hint-maxLines=\"3\">" + title + "</text>" +
                            "</binding>";

                        wideBinding =
                            "<binding template=\"TileWide\">" +
                            "<group>" +
                            "<subgroup hint-weight=\"38\">" +
                            "<image src=\"" + img + "\" hint-removeMargin=\"false\" hint-align=\"stretch\" />" +
                            "</subgroup>" +
                            "<subgroup hint-weight=\"62\">" +
                            "<text hint-style=\"captionSubtle\" hint-maxLines=\"1\">" + subtitle + "</text>" +
                            "<text hint-style=\"caption\" hint-wrap=\"true\" hint-maxLines=\"4\">" + title + "</text>" +
                            "</subgroup>" +
                            "</group>" +
                            "</binding>";

                        largeBinding =
                            "<binding template=\"TileLarge\">" +
                            "<image src=\"" + img + "\" hint-removeMargin=\"false\" />" +
                            "<text hint-style=\"captionSubtle\" hint-maxLines=\"1\">" + subtitle + "</text>" +
                            "<text hint-style=\"body\" hint-wrap=\"true\" hint-maxLines=\"3\">" + title + "</text>" +
                            "</binding>";
                    }
                    else
                    {
                        mediumBinding =
                            "<binding template=\"TileMedium\">" +
                            "<text hint-style=\"captionSubtle\" hint-maxLines=\"1\">" + source + "</text>" +
                            "<text hint-style=\"caption\" hint-wrap=\"true\" hint-maxLines=\"3\">" + title + "</text>" +
                            "</binding>";

                        wideBinding =
                            "<binding template=\"TileWide\">" +
                            "<text hint-style=\"captionSubtle\" hint-maxLines=\"1\">" + subtitle + "</text>" +
                            "<text hint-style=\"body\" hint-wrap=\"true\" hint-maxLines=\"3\">" + title + "</text>" +
                            "</binding>";

                        largeBinding =
                            "<binding template=\"TileLarge\">" +
                            "<text hint-style=\"captionSubtle\" hint-maxLines=\"1\">" + subtitle + "</text>" +
                            "<text hint-style=\"subtitle\" hint-wrap=\"true\" hint-maxLines=\"4\">" + title + "</text>" +
                            "</binding>";
                    }

                    var xml =
                        "<tile>" +
                        "<visual branding=\"nameAndLogo\">" +
                        mediumBinding +
                        wideBinding +
                        largeBinding +
                        "</visual>" +
                        "</tile>";

                    var doc = new XmlDocument();
                    doc.LoadXml(xml);
                    updater.Update(new TileNotification(doc));
                }
            }
            catch
            {
            }
        }
    }
}
