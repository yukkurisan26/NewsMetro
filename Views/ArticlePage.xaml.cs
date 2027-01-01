using System;
using System.Threading.Tasks;
using NewsMetro.Models;
using NewsMetro.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace NewsMetro.Views
{
    public sealed partial class ArticlePage : Page
    {
        private NewsArticle _article;
        private bool _isSaved;
        private double _fontSize = 16;
        private string _detectedCouponCode = string.Empty;

        private static readonly System.Text.RegularExpressions.Regex CouponCodeRegex = new System.Text.RegularExpressions.Regex(
            "(?:クーポンコード|プロモコード|キャンペーンコード|割引コード|コード)\\s*[:：\\s「『]\\s*([A-Z0-9][A-Z0-9_-]{3,24})",
            System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        public ArticlePage()
        {
            InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _article = e.Parameter as NewsArticle;
            if (_article == null) return;

            var brush = ColorHelperFromHex.ToBrush(_article.SourceColorHex, "#00A4EF");
            AccentStripe.Fill = brush;
            SourceBadge.Background = brush;
            ReaderBusyRing.Foreground = brush;

            SourceText.Text = _article.SourceName;
            DateText.Text = _article.FullDateDisplay;
            TitleText.Text = _article.Title;
            BodyTextBlock.Text = string.IsNullOrWhiteSpace(_article.Summary)
                ? "記事を取得しています…"
                : _article.Summary;

            SetHeroImage(_article.ImageUrl);

            var saved = await StorageService.LoadBookmarksAsync();
            _isSaved = saved.Exists(a => string.Equals(a.Link, _article.Link, StringComparison.OrdinalIgnoreCase));
            UpdateBookmarkButton();

            await LoadFullArticleAsync();
        }

        private void SetHeroImage(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            try
            {
                HeroImage.Source = new BitmapImage(new Uri(url));
                HeroImageBorder.Visibility = Visibility.Visible;
            }
            catch
            {
            }
        }

        private async Task LoadFullArticleAsync()
        {
            if (_article == null) return;
            ReaderBusyPanel.Visibility = Visibility.Visible;
            ReaderBusyRing.IsActive = true;
            ReaderHintText.Text = string.Empty;

            try
            {
                var extracted = await ArticleExtractor.ExtractAsync(_article.Link, _article.Summary, _article.ImageUrl);
                if (!string.IsNullOrWhiteSpace(extracted.ImageUrl))
                {
                    _article.ImageUrl = extracted.ImageUrl;
                    SetHeroImage(extracted.ImageUrl);
                }

                if (!string.IsNullOrWhiteSpace(extracted.BodyText))
                {
                    BodyTextBlock.Text = extracted.BodyText;
                    TryDetectCouponCode(_article.Title + "\n" + extracted.BodyText);
                }
                else
                {
                    BodyTextBlock.Text = "本文を取得できませんでした。下のボタンから元ページを開いてください。";
                }

                ReaderHintText.Text = extracted.IsPartial
                    ? "※ このサイトは RSS 要約のみ表示しています（必要なら下のボタンから元ページを開けます）。"
                    : "アプリ内リーダーで本文を表示中";
            }
            catch
            {
                ReaderHintText.Text = "※ 本文取得に失敗したため要約を表示しています。";
            }
            finally
            {
                ReaderBusyRing.IsActive = false;
                ReaderBusyPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateBookmarkButton()
        {
            BookmarkButton.Icon = new SymbolIcon(_isSaved ? Symbol.UnFavorite : Symbol.Favorite);
            BookmarkButton.Label = _isSaved ? "解除" : "保存";
        }

        private async void ReloadArticle_Click(object sender, RoutedEventArgs e)
        {
            await LoadFullArticleAsync();
        }

        private void FontLarger_Click(object sender, RoutedEventArgs e)
        {
            if (_fontSize < 24)
            {
                _fontSize += 2;
                BodyTextBlock.FontSize = _fontSize;
                BodyTextBlock.LineHeight = _fontSize + 10;
            }
        }

        private void FontSmaller_Click(object sender, RoutedEventArgs e)
        {
            if (_fontSize > 12)
            {
                _fontSize -= 2;
                BodyTextBlock.FontSize = _fontSize;
                BodyTextBlock.LineHeight = _fontSize + 10;
            }
        }

        private async void BookmarkButton_Click(object sender, RoutedEventArgs e)
        {
            if (_article == null) return;
            if (_isSaved)
            {
                await StorageService.RemoveBookmarkAsync(_article.Link);
                _isSaved = false;
                StatusText.Text = "保存済みから解除しました";
            }
            else
            {
                await StorageService.SaveBookmarkAsync(_article);
                _isSaved = true;
                StatusText.Text = "保存済みに追加しました";
            }
            UpdateBookmarkButton();
        }

        private async void OpenBrowser_Click(object sender, RoutedEventArgs e)
        {
            if (_article == null || string.IsNullOrWhiteSpace(_article.Link)) return;
            Uri uri;
            if (!Uri.TryCreate(_article.Link, UriKind.Absolute, out uri)) return;

            if (StorageService.PreferredBrowser == "venetium")
            {
                try
                {
                    var opts = new LauncherOptions
                    {
                        TargetApplicationPackageFamilyName = StorageService.VenetiumPackageFamilyName
                    };
                    var ok = await Launcher.LaunchUriAsync(uri, opts);
                    if (ok) return;
                }
                catch
                {
                }
            }

            await Launcher.LaunchUriAsync(uri);
        }

        private void TryDetectCouponCode(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var m = CouponCodeRegex.Match(text);
            if (m.Success)
            {
                _detectedCouponCode = m.Groups[1].Value.Trim();
                CouponCodeText.Text = _detectedCouponCode;
                CouponCodeBanner.Visibility = Visibility.Visible;
            }
        }

        private void CopyCouponCode_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_detectedCouponCode)) return;
            var pkg = new DataPackage();
            pkg.SetText(_detectedCouponCode);
            Clipboard.SetContent(pkg);
            StatusText.Text = "クーポンコードをコピーしました: " + _detectedCouponCode;
        }

        private void CopyUrl_Click(object sender, RoutedEventArgs e)
        {
            if (_article == null || string.IsNullOrWhiteSpace(_article.Link)) return;
            var pkg = new DataPackage();
            pkg.SetText(_article.Link);
            Clipboard.SetContent(pkg);
            StatusText.Text = "記事 URL をコピーしました";
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }
    }
}
