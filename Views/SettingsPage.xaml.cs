using System;
using System.Collections.Generic;
using NewsMetro.Models;
using NewsMetro.Services;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace NewsMetro.Views
{
    public sealed partial class SettingsPage : Page
    {
        private List<FeedSource> _feeds = new List<FeedSource>();
        private bool _isLoading = true;

        public SettingsPage()
        {
            InitializeComponent();
            var pref = StorageService.PreferredBrowser;
            BrowserBox.SelectedIndex = pref == "default" ? 1 : 0;
            FeedChannelBox.SelectedIndex = 0;
            _isLoading = false;
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            await ReloadFeedsAsync();
        }

        private async System.Threading.Tasks.Task ReloadFeedsAsync()
        {
            _feeds = await StorageService.LoadCustomFeedsAsync();
            CustomFeedsList.ItemsSource = null;
            CustomFeedsList.ItemsSource = _feeds;
        }

        private void BrowserBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoading) return;
            var item = BrowserBox.SelectedItem as ComboBoxItem;
            if (item != null) StorageService.PreferredBrowser = item.Tag as string;
        }

        private async void AddFeed_Click(object sender, RoutedEventArgs e)
        {
            var name = (FeedNameBox.Text ?? string.Empty).Trim();
            var url = (FeedUrlBox.Text ?? string.Empty).Trim();
            var chItem = FeedChannelBox.SelectedItem as ComboBoxItem;
            var channelId = chItem != null ? chItem.Tag as string : "top";

            if (string.IsNullOrEmpty(name) || (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
            {
                StatusText.Text = "サイト名と http(s):// から始まる RSS/Atom URL を入力してください。";
                return;
            }

            _feeds.Add(new FeedSource
            {
                Name = name,
                Url = url,
                ChannelId = channelId,
                BadgeColorHex = "#00897B",
                IsCustom = true
            });
            await StorageService.SaveCustomFeedsAsync(_feeds);
            FeedNameBox.Text = string.Empty;
            FeedUrlBox.Text = string.Empty;
            StatusText.Text = string.Format("「{0}」を追加しました。メイン画面で更新してください。", name);
            await ReloadFeedsAsync();
        }

        private async void DeleteFeed_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var url = btn != null ? btn.Tag as string : null;
            if (string.IsNullOrEmpty(url)) return;
            _feeds.RemoveAll(f => string.Equals(f.Url, url, StringComparison.OrdinalIgnoreCase));
            await StorageService.SaveCustomFeedsAsync(_feeds);
            await ReloadFeedsAsync();
            StatusText.Text = "カスタムフィードを削除しました。";
        }

        private async void ClearBookmarks_Click(object sender, RoutedEventArgs e)
        {
            await StorageService.ClearBookmarksAsync();
            StatusText.Text = "保存済み記事をすべて削除しました。";
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }
    }
}
