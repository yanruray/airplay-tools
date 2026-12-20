using System.Globalization;
using System.Net;
using System.Runtime.Serialization.Plists;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;

namespace AirPlayTools.AirPlay;

public sealed record MediaSource(string Url, string? YoutubeId, double Start)
{
    public static MediaSource? Parse(string? text, double start = 0, string? sender = null)
    {
        text = text?.Trim();
        if (text != null && Regex.IsMatch(text, @"\A[a-zA-Z0-9_-]{11}\z"))
            text = "https://www.youtube.com/watch?v=" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("https" or "http") || uri.UserInfo != "" || uri.IsLoopback ||
            !double.IsFinite(start) || start < 0 || start > 1) return null;
        string host = uri.IdnHost.ToLowerInvariant();
        var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtu.be" or "www.youtube-nocookie.com" or "music.youtube.com")
        {
            string? id = host == "youtu.be" ? parts.FirstOrDefault() :
                parts.Length >= 2 && parts[0] is "embed" or "shorts" or "live" ? parts[1] :
                System.Web.HttpUtility.ParseQueryString(uri.Query)["v"];
            return id != null && Regex.IsMatch(id, @"\A[a-zA-Z0-9_-]{11}\z") ? new(uri.AbsoluteUri, id, start) : null;
        }
        if (!Regex.IsMatch(uri.AbsolutePath, @"\.(mp4|m4v|webm|m3u8)$", RegexOptions.IgnoreCase)) return null;
        if (IPAddress.TryParse(uri.DnsSafeHost, out var addr))
        {
            if (!IPAddress.TryParse(sender, out var peer) || !addr.MapToIPv6().Equals(peer.MapToIPv6())) return null;
        }
        else if (!host.Contains('.') || host.EndsWith(".local") || !uri.IsDefaultPort) return null;
        return new(uri.AbsoluteUri, null, start);
    }

    public static MediaSource? Read(RtspRequest request, string peer)
    {
        try
        {
            string? url = request.Headers.GetValueOrDefault("Content-Location");
            double start = 0;
            if (request.Body.AsSpan().StartsWith("bplist"u8))
            {
                using var stream = new MemoryStream(request.Body);
                var data = new BinaryPlistReader().ReadObject(stream);
                url = data["Content-Location"] as string;
                if (data.Contains("Start-Position")) start = Convert.ToDouble(data["Start-Position"], CultureInfo.InvariantCulture);
            }
            else foreach (var line in Encoding.UTF8.GetString(request.Body).Split('\n'))
            {
                var pair = line.Split(':', 2);
                if (pair.Length != 2) continue;
                if (pair[0].Equals("Content-Location", StringComparison.OrdinalIgnoreCase)) url = pair[1].Trim();
                if (pair[0].Equals("Start-Position", StringComparison.OrdinalIgnoreCase))
                    double.TryParse(pair[1], CultureInfo.InvariantCulture, out start);
            }
            return Parse(url, start, peer);
        }
        catch { return null; }
    }
}

public sealed class MediaPlayback(MediaSource source, string? sessionId)
{
    public string? SessionId { get; } = sessionId;
    public MediaSource Source { get; } = source;
    public volatile bool Visible;
    public volatile float Position, Duration, Rate;
    public event Action<string, double>? Control;
    public void Send(string cmd, double value) => Control?.Invoke(cmd, value);
}

public sealed partial class AirPlayServer
{
    public event Action<int,MediaPlayback?>? MediaChanged;

    private bool StartVideo(int slot, MediaSource source, string? sessionId = null)
    {
        lock (_slotLock)
        {
            if (slot < 0 || slot >= MaxSlots || _slots[slot] is not {} session) return false;
            session.Playback = new MediaPlayback(source, sessionId);
            SetSlotMuted(slot, _slotMuted[slot]);
            MediaChanged?.Invoke(slot, session.Playback);
            return true;
        }
    }

    public void UpdateVideo(int slot, MediaPlayback playback, bool playing)
    {
        lock (_slotLock)
        {
            if (_slots[slot] is not {} session || session.Playback != playback) return;
            playback.Visible = playing;
            if (!playing)
            {
                session.Playback = null;
                MediaChanged?.Invoke(slot, null);
                if (session.MediaOnly) { ReleaseSlot(slot, session); return; }
            }
            SetSlotMuted(slot, _slotMuted[slot]);
        }
    }

    // Legacy AirPlay uses a separate reverse HTTP connection for state events.
    private async Task VideoEventsAsync(RtspRequest req, Stream transport, string peer, CancellationToken ct)
    {
        var upgrade = new RtspResponse { Protocol = "HTTP/1.1", StatusCode = 101, ReasonPhrase = "Switching Protocols" };
        upgrade.Headers["Connection"] = "Upgrade";
        upgrade.Headers["Upgrade"] = "PTTH/1.0";
        await upgrade.WriteToAsync(transport, ct).ConfigureAwait(false);
        string? sid = req.Headers.GetValueOrDefault("X-Apple-Session-ID");
        string last = "stopped";
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(ct);
        try
        {
            var reply = RtspParser.ReadRequestAsync(transport, cancel.Token);
            while (!ct.IsCancellationRequested)
            {
                if (reply.IsCompleted)
                {
                    if (await reply.ConfigureAwait(false) == null) break;
                    reply = RtspParser.ReadRequestAsync(transport, cancel.Token);
                }
                MediaPlayback? p;
                lock (_slotLock) p = _slots.FirstOrDefault(s => s?.ClientIp == peer)?.Playback;
                if (p?.SessionId != null && sid != null && p.SessionId != sid) p = null;
                string state = p == null ? "stopped" : !p.Visible ? "loading" : p.Rate == 0 ? "paused" : "playing";
                if (state != last)
                {
                    var body = Encoding.UTF8.GetBytes($"<plist version=\"1.0\"><dict><key>category</key><string>video</string><key>state</key><string>{state}</string></dict></plist>");
                    var header = "POST /event HTTP/1.1\r\nContent-Type: text/x-apple-plist+xml\r\n" +
                        (Guid.TryParse(sid, out _) ? $"X-Apple-Session-ID: {sid}\r\n" : "") +
                        $"Content-Length: {body.Length}\r\n\r\n";
                    await transport.WriteAsync(Encoding.ASCII.GetBytes(header), ct).ConfigureAwait(false);
                    await transport.WriteAsync(body, ct).ConfigureAwait(false);
                    last = state;
                }
                await Task.Delay(250,ct).ConfigureAwait(false);
            }
        }
        finally { cancel.Cancel(); }
    }

    private bool HandleVideo(RtspRequest req, RtspResponse resp, string peer)
    {
        var path = req.Path.Split('?', 2);
        string route = req.Method + " " + path[0];
        if (route is not ("POST /play" or "POST /stop" or "POST /scrub" or "GET /scrub" or
            "POST /rate" or "GET /playback-info" or "GET /server-info")) return false;
        resp.Headers["Content-Length"] = "0";
        void Plist(string body)
        {
            resp.Headers["Content-Type"] = "text/x-apple-plist+xml";
            resp.Body = Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?><plist version=\"1.0\"><dict>" + body + "</dict></plist>");
        }
        void Error(int code, string reason) { resp.StatusCode = code; resp.ReasonPhrase = reason; }
        if (route == "GET /server-info")
        {
            Plist($"<key>deviceid</key><string>{DeviceMac}</string><key>features</key><integer>{FeaturesForPeer(peer)}</integer><key>model</key><string>AppleTV3,2</string><key>protovers</key><string>1.0</string><key>srcvers</key><string>220.68</string>");
            return true;
        }
        var source = route == "POST /play" ? MediaSource.Read(req, peer) : null;
        lock (_slotLock)
        {
            var session = _slots.FirstOrDefault(s => s?.ClientIp == peer);
            string? sid = req.Headers.GetValueOrDefault("X-Apple-Session-ID");
            if (route != "POST /play" && sid != null && session?.Playback?.SessionId is string activeId && sid != activeId)
            {
                Error(404, "No active session");
                return true;
            }
            if (route == "POST /play")
            {
                if (source == null)
                {
                    if (session?.Playback is {} old) UpdateVideo(session.SlotIndex, old, false);
                    Error(415, "Unsupported Media Type");
                    Log("影片來源不支援，保留鏡像");
                    return true;
                }
                session ??= new AirPlaySession(Guid.NewGuid().ToString(), peer) { MediaOnly = true, DeviceName = "AirPlay Video" };
                if (!StartVideo(TryAllocateSlot(session), source, sid)) Error(503, "No available slot");
                return true;
            }
            var p = session?.Playback;
            if (route == "POST /stop")
            {
                if (p != null) UpdateVideo(session!.SlotIndex, p, false);
            }
            else if (route == "GET /playback-info")
            {
                Plist(FormattableString.Invariant($"<key>duration</key><real>{p?.Duration ?? 0}</real><key>position</key><real>{p?.Position ?? 0}</real><key>rate</key><real>{p?.Rate ?? 0}</real><key>readyToPlay</key><{(p?.Visible == true ? "true" : "false")}/>"));
            }
            else if (p == null) Error(404, "No active video");
            else if (route == "GET /scrub")
            {
                resp.Headers["Content-Type"] = "text/parameters";
                resp.Body = Encoding.ASCII.GetBytes(FormattableString.Invariant($"duration: {p.Duration}\r\nposition: {p.Position}\r\n"));
            }
            else
            {
                bool seek = route == "POST /scrub";
                var args = System.Web.HttpUtility.ParseQueryString(path.ElementAtOrDefault(1) ?? "");
                if (!double.TryParse(args[seek ? "position" : "value"], CultureInfo.InvariantCulture, out double v)
                    || !double.IsFinite(v) || v < 0 || (!seek && v > 1)) Error(400,"Bad parameter");
                else p.Send(seek ? "seek" : "rate", v);
            }
        }
        return true;
    }
}
