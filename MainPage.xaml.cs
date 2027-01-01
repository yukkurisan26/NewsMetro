using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NewsMetro.Models;
using NewsMetro.Services;
using NewsMetro.Views;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace NewsMetro
{
    public sealed partial class MainPage : Page
    {
        private readonly NewsService _news = new NewsService();
        private readonly List<NewsChannel> _channels = DefaultChannels.Create();
        private readonly Dictionary<string, List<NewsArticle>> _cache = new Dictionary<string, List<NewsArticle>>();
        private readonly Dictionary<string, Button> _tabButtons = new Dictionary<string, Button>();
        private List<FeedSource> _customFeeds = new List<FeedSource>();
        private string _activeChannelId = "top";
        private List<NewsArticle> _currentItems = new List<NewsArticle>();
        private bool _isLoading;

        public MainPage()
        {
            InitializeComponent();
            NavigationCacheMode = NavigationCacheMode.Enabled;
            BuildChannelTabs();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _customFeeds = await StorageService.LoadCustomFeedsAsync();
            if (_currentItems.Count == 0 && !_isLoading)
            {
                await SelectChannelAsync(_activeChannelId, false);
            }
            else if (_activeChannelId == "saved")
            {
                await SelectChannelAsync("saved", true);
            }
        }

        private void BuildChannelTabs()
        {
            ChannelBar.Children.Clear();
            _tabButtons.Clear();

            foreach (var ch in _channels)
            {
                AddChannelButton(ch.Id, ch.Title, ch.AccentHex);
            }
            AddChannelButton("saved", "保存済み", "#00897B");
        }

        private void AddChannelButton(string id, string title, string accentHex)
        {
            var btn = new Button
            {
                Content = title,
                Tag = id,
                FontSize = 14,
                FontWeight = Windows.UI.Text.FontWeights.SemiBold,
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 6, 0),
                BorderThickness = new Thickness(0, 0, 0, 3),
                BorderBrush = ColorHelperFromHex.ToBrush(accentHex, "#00A4EF"),
                Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x16, 0x1A, 0x20)),
                Foreground = new SolidColorBrush(Colors.White)
            };
            btn.Click += async (s, e) => await SelectChannelAsync(id, false);
            ChannelBar.Children.Add(btn);
            _tabButtons[id] = btn;
        }

        private void HighlightActiveTab(string channelId, string accentHex)
        {
            var accent = ColorHelperFromHex.ToBrush(accentHex, "#00A4EF");
            AccentStripe.Fill = accent;
            HeaderAccentText.Foreground = accent;
            BusyRing.Foreground = accent;

            foreach (var kv in _tabButtons)
            {
                if (kv.Key == channelId)
                {
                    kv.Value.Background = accent;
                    kv.Value.Foreground = new SolidColorBrush(Colors.White);
                    ScrollTabIntoView(kv.Value);
                }
                else
                {
                    kv.Value.Background = new SolidColorBrush(Color.FromArgb(0xFF, 0x16, 0x1A, 0x20));
                    kv.Value.Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xC8, 0xD0, 0xDC));
                }
            }
        }

        private void ScrollTabIntoView(Button activeBtn)
        {
            try
            {
                var transform = activeBtn.TransformToVisual(ChannelBar);
                var pt = transform.TransformPoint(new Windows.Foundation.Point(0, 0));
                var target = Math.Max(0, pt.X - 60);
                ChannelScroll.ChangeView(target, null, null, false);
            }
            catch
            {
            }
        }

        private List<string> GetChannelOrder()
        {
            var order = _channels.Select(c => c.Id).ToList();
            order.Add("saved");
            return order;
        }

        private async void SwipeHost_ManipulationCompleted(object sender, Windows.UI.Xaml.Input.ManipulationCompletedRoutedEventArgs e)
        {
            var dx = e.Cumulative.Translation.X;
            var dy = e.Cumulative.Translation.Y;
            if (Math.Abs(dx) < 60 || Math.Abs(dx) < Math.Abs(dy) * 1.4) return;

            var order = GetChannelOrder();
            var idx = order.IndexOf(_activeChannelId);
            if (idx < 0) return;

            int nextIdx = dx < 0 ? idx + 1 : idx - 1;
            if (nextIdx >= 0 && nextIdx < order.Count)
            {
                await SelectChannelAsync(order[nextIdx], false);
            }
        }

        private async Task SelectChannelAsync(string channelId, bool forceRefresh)
        {
            _activeChannelId = channelId;

            if (channelId == "saved")
            {
                HighlightActiveTab("saved", "#00897B");
                SetBusy(true);
                try
                {
                    var saved = await StorageService.LoadBookmarksAsync();
                    _currentItems = saved;
                    ApplyFilter();
                    StatusText.Text = string.Format("保存 {0}件", saved.Count);
                }
                finally
                {
                    SetBusy(false);
                }
                return;
            }

            var channel = _channels.FirstOrDefault(c => c.Id == channelId) ?? _channels[0];
            HighlightActiveTab(channel.Id, channel.AccentHex);

            if (!forceRefresh && _cache.ContainsKey(channel.Id))
            {
                _currentItems = _cache[channel.Id];
                ApplyFilter();
                StatusText.Text = string.Format("{0}件", _currentItems.Count);
                return;
            }

            SetBusy(true);
            StatusText.Text = "取得中…";
            try
            {
                var articles = await _news.FetchChannelAsync(channel, _customFeeds);
                _cache[channel.Id] = articles;
                _currentItems = articles;
                ApplyFilter();
                StatusText.Text = string.Format("{0}件 ({1:HH:mm})", articles.Count, DateTime.Now);
                LiveTileService.UpdateFromArticles(articles);
                StartImageEnrichment(articles);
            }
            catch
            {
                StatusText.Text = "取得エラー";
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void StartImageEnrichment(List<NewsArticle> articles)
        {
            if (articles == null || articles.Count == 0) return;
            var targets = articles
                .Where(a => string.IsNullOrWhiteSpace(a.ImageUrl) && !string.IsNullOrWhiteSpace(a.Link))
                .Take(12)
                .ToList();
            if (targets.Count == 0) return;

            bool updatedAny = false;
            var sem = new System.Threading.SemaphoreSlim(3);
            var tasks = targets.Select(async article =>
            {
                await sem.WaitAsync();
                try
                {
                    var img = await ArticleExtractor.FetchOgImageAsync(article.Link);
                    if (!string.IsNullOrWhiteSpace(img))
                    {
                        updatedAny = true;
                        await Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, () =>
                        {
                            article.ImageUrl = img;
                        });
                    }
                }
                finally
                {
                    sem.Release();
                }
            }).ToArray();

            await Task.WhenAll(tasks);
            if (updatedAny)
            {
                LiveTileService.UpdateFromArticles(articles);
            }
        }

        private void ApplyFilter()
        {
            var q = (SearchBox.Text ?? string.Empty).Trim();
            IEnumerable<NewsArticle> view = _currentItems;
            if (!string.IsNullOrEmpty(q))
            {
                view = _currentItems.Where(a =>
                    (a.Title != null && a.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (a.SourceName != null && a.SourceName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (a.Summary != null && a.Summary.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0));
            }
            var list = view.ToList();
            ArticlesList.ItemsSource = list;
            EmptyText.Visibility = list.Count == 0 && !_isLoading ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetBusy(bool busy)
        {
            _isLoading = busy;
            BusyRing.IsActive = busy;
            if (busy) EmptyText.Visibility = Visibility.Collapsed;
        }

        private void ArticlesList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var article = e.ClickedItem as NewsArticle;
            if (article != null)
            {
                Frame.Navigate(typeof(ArticlePage), article);
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            _customFeeds = await StorageService.LoadCustomFeedsAsync();
            await SelectChannelAsync(_activeChannelId, true);
        }

        private async void RefreshAllButton_Click(object sender, RoutedEventArgs e)
        {
            _customFeeds = await StorageService.LoadCustomFeedsAsync();
            _cache.Clear();
            await SelectChannelAsync(_activeChannelId, true);
        }

        private async void SavedButton_Click(object sender, RoutedEventArgs e)
        {
            await SelectChannelAsync("saved", true);
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchPanel.Visibility = SearchPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            if (SearchPanel.Visibility == Visibility.Visible)
            {
                SearchBox.Focus(FocusState.Programmatic);
            }
        }

        private void CloseSearch_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            SearchPanel.Visibility = Visibility.Collapsed;
            ApplyFilter();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(SettingsPage));
        }
    }
}
