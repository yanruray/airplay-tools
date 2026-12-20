using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using AirPlayTools.AirPlay;

namespace AirPlayTools.Controls;

public partial class DeviceSlotView
{
    private WebView2CompositionControl? _browser;
    private MediaPlayback? _playback;
    private CancellationTokenSource? _deadline;
    public event Action<int, MediaPlayback, bool>? VideoState;

    private void StopVideo_Click(object sender, RoutedEventArgs e)
    {
        if (_playback != null) VideoState?.Invoke(_slotIndex, _playback, false);
    }

    private void Command(string cmd, double value)
    {
        var current = _playback;
        Dispatcher.BeginInvoke(() =>
        {
            if (current != _playback) return;
            _browser?.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(new { cmd, value }));
        });
    }

    public async void SetVideo(MediaPlayback? media)
    {
        if (_playback != null) _playback.Control -= Command;
        _deadline?.Cancel();
        _deadline?.Dispose();
        _deadline = null;
        _playback = media;
        StopPlayer.Visibility = Visibility.Collapsed;
        PlayerHost.Opacity = 0;
        PlayerHost.IsHitTestVisible = false;
        PlayerHost.Children.Clear();
        _browser?.Dispose();
        _browser = null;
        if (media == null) return;
        VideoDiagnostic?.Invoke(media.Source.YoutubeId == null ? "開始載入獨立影片" : "開始載入 YouTube 播放器");
        media.Control += Command;
        _deadline = new CancellationTokenSource();
        var token = _deadline.Token;
        void End(string reason)
        {
            if (_playback != media) return;
            VideoDiagnostic?.Invoke($"影片結束或返回鏡像：{reason}");
            VideoState?.Invoke(_slotIndex, media, false);
        }
        try
        {
            var view = _browser = new WebView2CompositionControl();
            PlayerHost.Children.Add(view);
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AirPlayTools","WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, folder, new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
            if (token.IsCancellationRequested) return;
            await view.EnsureCoreWebView2Async(env);
            if (token.IsCancellationRequested) return;
            var core = view.CoreWebView2;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.IsMuted = _isMuted;
            core.NewWindowRequested += (_, e) => e.Handled = true;
            core.DownloadStarting += (_, e) => e.Cancel = true;
            core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            core.ProcessFailed += (_, _) => End("WebView2");
            var src = media.Source;
            string page = (src.YoutubeId == null && src.Url.StartsWith("http:") ? "http" : "https") + "://airplaytools.example/player.html";
            core.NavigationStarting += (_, e) => e.Cancel = e.Uri != page;
            core.AddWebResourceRequestedFilter(page, CoreWebView2WebResourceContext.Document);
            core.WebResourceRequested += (_, e) =>
            {
                if (e.Request.Uri == page)
                    e.Response = env.CreateWebResourceResponse(typeof(DeviceSlotView).Assembly.GetManifestResourceStream("player.html"),
                        200, "OK", "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
            };
            core.WebMessageReceived += (_, e) =>
            {
                if (e.Source != page || _playback != media) return;
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                var msg = doc.RootElement;
                switch (msg.GetProperty("event").GetString())
                {
                    case "ready":
                        core.PostWebMessageAsJson(JsonSerializer.Serialize(new { cmd="start", url=src.Url, id=src.YoutubeId, fraction=src.Start }));
                        break;
                    case "playing":
                        VideoDiagnostic?.Invoke("獨立影片開始播放");
                        media.Rate = 1;
                        StopPlayer.Visibility = Visibility.Visible;
                        PlayerHost.Opacity = 1;
                        PlayerHost.IsHitTestVisible = true;
                        VideoState?.Invoke(_slotIndex, media, true);
                        break;
                    case "status":
                        media.Duration = msg.GetProperty("duration").GetSingle();
                        media.Position = msg.GetProperty("position").GetSingle();
                        media.Rate = msg.GetProperty("rate").GetSingle();
                        break;
                    case "failed": End(msg.GetProperty("reason").GetString() ?? "failed"); break;
                    case "ended": End("ended"); break;
                }
            };
            core.Navigate(page);
            await Task.Delay(20000, token);
            if (!media.Visible) End("播放逾時");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { End(ex.GetType().Name); }
    }
}
