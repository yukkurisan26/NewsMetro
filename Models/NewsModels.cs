using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace NewsMetro.Models
{
    public sealed class FeedSource
    {
        public string Name { get; set; }
        public string Url { get; set; }
        public string ChannelId { get; set; }
        public string BadgeColorHex { get; set; }
        public bool IsCustom { get; set; }

        public string DisplayLine
        {
            get { return string.Format("[{0}] {1}", ChannelId, Name); }
        }
    }

    public sealed class NewsChannel
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string AccentHex { get; set; }
        public List<FeedSource> Sources { get; set; } = new List<FeedSource>();
    }

    public sealed class NewsArticle : INotifyPropertyChanged
    {
        private string _imageUrl;

        public event PropertyChangedEventHandler PropertyChanged;

        public string Id { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string Link { get; set; }
        public string SourceName { get; set; }
        public string SourceColorHex { get; set; }
        public string ChannelId { get; set; }
        public DateTimeOffset PublishedAt { get; set; }

        public string ImageUrl
        {
            get { return _imageUrl; }
            set
            {
                if (_imageUrl != value)
                {
                    _imageUrl = value;
                    OnPropertyChanged();
                    OnPropertyChanged("HasImageVisibility");
                    OnPropertyChanged("NoImageVisibility");
                }
            }
        }

        public string PublishedDisplay
        {
            get
            {
                if (PublishedAt == DateTimeOffset.MinValue) return string.Empty;
                var diff = DateTimeOffset.Now - PublishedAt.ToLocalTime();
                if (diff.TotalMinutes < 1) return "たった今";
                if (diff.TotalMinutes < 60) return string.Format("{0}分前", (int)diff.TotalMinutes);
                if (diff.TotalHours < 24) return string.Format("{0}時間前", (int)diff.TotalHours);
                return PublishedAt.ToLocalTime().ToString("MM/dd HH:mm");
            }
        }

        public string FullDateDisplay
        {
            get
            {
                if (PublishedAt == DateTimeOffset.MinValue) return string.Empty;
                return PublishedAt.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
            }
        }

        public SolidColorBrush SourceBrush
        {
            get { return ColorHelperFromHex.ToBrush(SourceColorHex, "#00A4EF"); }
        }

        public Visibility HasImageVisibility
        {
            get { return string.IsNullOrWhiteSpace(ImageUrl) ? Visibility.Collapsed : Visibility.Visible; }
        }

        public Visibility NoImageVisibility
        {
            get { return string.IsNullOrWhiteSpace(ImageUrl) ? Visibility.Visible : Visibility.Collapsed; }
        }

        public Visibility HasSummaryVisibility
        {
            get { return string.IsNullOrWhiteSpace(Summary) ? Visibility.Collapsed : Visibility.Visible; }
        }

        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

    public sealed class ExtractedArticle
    {
        public string ImageUrl { get; set; }
        public string BodyText { get; set; }
        public bool IsPartial { get; set; }
    }

    public static class ColorHelperFromHex
    {
        public static SolidColorBrush ToBrush(string hex, string fallbackHex)
        {
            var target = string.IsNullOrWhiteSpace(hex) ? fallbackHex : hex.Trim();
            if (target.StartsWith("#")) target = target.Substring(1);
            try
            {
                if (target.Length == 6)
                {
                    var r = Convert.ToByte(target.Substring(0, 2), 16);
                    var g = Convert.ToByte(target.Substring(2, 2), 16);
                    var b = Convert.ToByte(target.Substring(4, 2), 16);
                    return new SolidColorBrush(Color.FromArgb(0xFF, r, g, b));
                }
            }
            catch
            {
            }
            return new SolidColorBrush(Color.FromArgb(0xFF, 0x00, 0xA4, 0xEF));
        }
    }

    public static class DefaultChannels
    {
        public static List<NewsChannel> Create()
        {
            return new List<NewsChannel>
            {
                new NewsChannel
                {
                    Id = "top",
                    Title = "トップ",
                    AccentHex = "#00A4EF",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "NHK 主要", Url = "https://www.nhk.or.jp/rss/news/cat0.xml", ChannelId = "top", BadgeColorHex = "#0078D7" },
                        new FeedSource { Name = "Yahoo! 主要", Url = "https://news.yahoo.co.jp/rss/topics/top-picks.xml", ChannelId = "top", BadgeColorHex = "#E53935" }
                    }
                },
                new NewsChannel
                {
                    Id = "coupon",
                    Title = "クーポン",
                    AccentHex = "#FF4081",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "クーポン・セール", Url = "https://news.google.com/rss/search?q=%E3%82%AF%E3%83%BC%E3%83%9D%E3%83%B3+OR+%E3%82%BB%E3%83%BC%E3%83%AB+OR+%E3%82%AD%E3%83%A3%E3%83%B3%E3%83%9A%E3%83%BC%E3%83%B3&hl=ja&gl=JP&ceid=JP:ja", ChannelId = "coupon", BadgeColorHex = "#FF4081" },
                        new FeedSource { Name = "コンビニお得", Url = "https://news.google.com/rss/search?q=%E3%82%B3%E3%83%B3%E3%83%93%E3%83%8B+%E3%82%AF%E3%83%BC%E3%83%9D%E3%83%B3+OR+%E5%89%B2%E5%BC%95+OR+%E7%84%A1%E6%96%99&hl=ja&gl=JP&ceid=JP:ja", ChannelId = "coupon", BadgeColorHex = "#E91E63" },
                        new FeedSource { Name = "グルメWatch", Url = "https://gourmet.watch.impress.co.jp/data/rss/1.0/grw/feed.rdf", ChannelId = "coupon", BadgeColorHex = "#FB8C00" }
                    }
                },
                new NewsChannel
                {
                    Id = "domestic",
                    Title = "社会・政治",
                    AccentHex = "#E53935",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "NHK 社会", Url = "https://www.nhk.or.jp/rss/news/cat1.xml", ChannelId = "domestic", BadgeColorHex = "#0078D7" },
                        new FeedSource { Name = "NHK 政治", Url = "https://www.nhk.or.jp/rss/news/cat4.xml", ChannelId = "domestic", BadgeColorHex = "#005A9E" },
                        new FeedSource { Name = "Yahoo! 国内", Url = "https://news.yahoo.co.jp/rss/topics/domestic.xml", ChannelId = "domestic", BadgeColorHex = "#E53935" }
                    }
                },
                new NewsChannel
                {
                    Id = "world",
                    Title = "国際",
                    AccentHex = "#1E88E5",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "NHK 国際", Url = "https://www.nhk.or.jp/rss/news/cat6.xml", ChannelId = "world", BadgeColorHex = "#0078D7" },
                        new FeedSource { Name = "Yahoo! 国際", Url = "https://news.yahoo.co.jp/rss/topics/world.xml", ChannelId = "world", BadgeColorHex = "#E53935" }
                    }
                },
                new NewsChannel
                {
                    Id = "business",
                    Title = "経済",
                    AccentHex = "#43A047",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "NHK 経済", Url = "https://www.nhk.or.jp/rss/news/cat5.xml", ChannelId = "business", BadgeColorHex = "#2E7D32" },
                        new FeedSource { Name = "Yahoo! 経済", Url = "https://news.yahoo.co.jp/rss/topics/business.xml", ChannelId = "business", BadgeColorHex = "#E53935" }
                    }
                },
                new NewsChannel
                {
                    Id = "tech",
                    Title = "テクノロジー",
                    AccentHex = "#8E24AA",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "ITmedia", Url = "https://rss.itmedia.co.jp/rss/2.0/news_bursts.xml", ChannelId = "tech", BadgeColorHex = "#D81B60" },
                        new FeedSource { Name = "GIGAZINE", Url = "https://gigazine.net/news/rss_2.0/", ChannelId = "tech", BadgeColorHex = "#FB8C00" },
                        new FeedSource { Name = "Publickey", Url = "https://www.publickey1.jp/atom.xml", ChannelId = "tech", BadgeColorHex = "#8E24AA" },
                        new FeedSource { Name = "Yahoo! IT", Url = "https://news.yahoo.co.jp/rss/topics/it.xml", ChannelId = "tech", BadgeColorHex = "#E53935" }
                    }
                },
                new NewsChannel
                {
                    Id = "fun",
                    Title = "エンタメ",
                    AccentHex = "#FB8C00",
                    Sources = new List<FeedSource>
                    {
                        new FeedSource { Name = "Yahoo! エンタメ", Url = "https://news.yahoo.co.jp/rss/topics/entertainment.xml", ChannelId = "fun", BadgeColorHex = "#FB8C00" },
                        new FeedSource { Name = "Yahoo! スポーツ", Url = "https://news.yahoo.co.jp/rss/topics/sports.xml", ChannelId = "fun", BadgeColorHex = "#43A047" },
                        new FeedSource { Name = "NHK スポーツ", Url = "https://www.nhk.or.jp/rss/news/cat7.xml", ChannelId = "fun", BadgeColorHex = "#0078D7" }
                    }
                }
            };
        }
    }
}
