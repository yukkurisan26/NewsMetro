using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NewsMetro.Models;
using Windows.Data.Json;
using Windows.Storage;

namespace NewsMetro.Services
{
    public static class StorageService
    {
        private const string BookmarksFile = "bookmarks.json";
        private const string CustomFeedsFile = "custom_feeds.json";
        private const string BrowserPrefKey = "PreferredBrowser"; // "venetium" or "default"

        public const string VenetiumPackageFamilyName = "Venetium_7p434m16tbgc6";

        public static string PreferredBrowser
        {
            get
            {
                object val;
                if (ApplicationData.Current.LocalSettings.Values.TryGetValue(BrowserPrefKey, out val) && val is string)
                {
                    return (string)val;
                }
                return "venetium";
            }
            set
            {
                ApplicationData.Current.LocalSettings.Values[BrowserPrefKey] = string.IsNullOrEmpty(value) ? "venetium" : value;
            }
        }

        public static async Task<List<NewsArticle>> LoadBookmarksAsync()
        {
            var list = new List<NewsArticle>();
            try
            {
                var item = await ApplicationData.Current.LocalFolder.TryGetItemAsync(BookmarksFile);
                var file = item as StorageFile;
                if (file == null) return list;

                var text = await FileIO.ReadTextAsync(file);
                JsonArray arr;
                if (!JsonArray.TryParse(text, out arr)) return list;

                for (int i = 0; i < arr.Count; i++)
                {
                    var obj = arr[i].GetObject();
                    DateTimeOffset dt;
                    DateTimeOffset.TryParse(obj.GetNamedString("publishedAt", string.Empty), out dt);
                    list.Add(new NewsArticle
                    {
                        Id = obj.GetNamedString("id", string.Empty),
                        Title = obj.GetNamedString("title", string.Empty),
                        Summary = obj.GetNamedString("summary", string.Empty),
                        Link = obj.GetNamedString("link", string.Empty),
                        ImageUrl = obj.GetNamedString("imageUrl", string.Empty),
                        SourceName = obj.GetNamedString("sourceName", string.Empty),
                        SourceColorHex = obj.GetNamedString("sourceColorHex", "#00A4EF"),
                        ChannelId = obj.GetNamedString("channelId", "saved"),
                        PublishedAt = dt
                    });
                }
            }
            catch
            {
            }
            return list;
        }

        public static async Task SaveBookmarkAsync(NewsArticle article)
        {
            var list = await LoadBookmarksAsync();
            foreach (var existing in list)
            {
                if (string.Equals(existing.Link, article.Link, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            list.Insert(0, article);
            await WriteBookmarksAsync(list);
        }

        public static async Task RemoveBookmarkAsync(string link)
        {
            var list = await LoadBookmarksAsync();
            list.RemoveAll(a => string.Equals(a.Link, link, StringComparison.OrdinalIgnoreCase));
            await WriteBookmarksAsync(list);
        }

        public static async Task ClearBookmarksAsync()
        {
            try
            {
                var item = await ApplicationData.Current.LocalFolder.TryGetItemAsync(BookmarksFile);
                if (item != null) await item.DeleteAsync();
            }
            catch
            {
            }
        }

        private static async Task WriteBookmarksAsync(List<NewsArticle> list)
        {
            var arr = new JsonArray();
            foreach (var a in list)
            {
                var obj = new JsonObject();
                obj.SetNamedValue("id", JsonValue.CreateStringValue(a.Id ?? string.Empty));
                obj.SetNamedValue("title", JsonValue.CreateStringValue(a.Title ?? string.Empty));
                obj.SetNamedValue("summary", JsonValue.CreateStringValue(a.Summary ?? string.Empty));
                obj.SetNamedValue("link", JsonValue.CreateStringValue(a.Link ?? string.Empty));
                obj.SetNamedValue("imageUrl", JsonValue.CreateStringValue(a.ImageUrl ?? string.Empty));
                obj.SetNamedValue("sourceName", JsonValue.CreateStringValue(a.SourceName ?? string.Empty));
                obj.SetNamedValue("sourceColorHex", JsonValue.CreateStringValue(a.SourceColorHex ?? "#00A4EF"));
                obj.SetNamedValue("channelId", JsonValue.CreateStringValue(a.ChannelId ?? "saved"));
                obj.SetNamedValue("publishedAt", JsonValue.CreateStringValue(a.PublishedAt.ToString("o")));
                arr.Add(obj);
            }

            var file = await ApplicationData.Current.LocalFolder.CreateFileAsync(BookmarksFile, CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteTextAsync(file, arr.Stringify());
        }

        public static async Task<List<FeedSource>> LoadCustomFeedsAsync()
        {
            var list = new List<FeedSource>();
            try
            {
                var item = await ApplicationData.Current.LocalFolder.TryGetItemAsync(CustomFeedsFile);
                var file = item as StorageFile;
                if (file == null) return list;

                var text = await FileIO.ReadTextAsync(file);
                JsonArray arr;
                if (!JsonArray.TryParse(text, out arr)) return list;

                for (int i = 0; i < arr.Count; i++)
                {
                    var obj = arr[i].GetObject();
                    list.Add(new FeedSource
                    {
                        Name = obj.GetNamedString("name", "カスタム"),
                        Url = obj.GetNamedString("url", string.Empty),
                        ChannelId = obj.GetNamedString("channelId", "top"),
                        BadgeColorHex = obj.GetNamedString("badgeColorHex", "#00897B"),
                        IsCustom = true
                    });
                }
            }
            catch
            {
            }
            return list;
        }

        public static async Task SaveCustomFeedsAsync(List<FeedSource> list)
        {
            var arr = new JsonArray();
            foreach (var f in list)
            {
                var obj = new JsonObject();
                obj.SetNamedValue("name", JsonValue.CreateStringValue(f.Name ?? "カスタム"));
                obj.SetNamedValue("url", JsonValue.CreateStringValue(f.Url ?? string.Empty));
                obj.SetNamedValue("channelId", JsonValue.CreateStringValue(f.ChannelId ?? "top"));
                obj.SetNamedValue("badgeColorHex", JsonValue.CreateStringValue(f.BadgeColorHex ?? "#00897B"));
                arr.Add(obj);
            }

            var file = await ApplicationData.Current.LocalFolder.CreateFileAsync(CustomFeedsFile, CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteTextAsync(file, arr.Stringify());
        }
    }
}
