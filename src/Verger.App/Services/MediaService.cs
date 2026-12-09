using System.Windows.Threading;
using Verger.Core.MenuBar;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Verger.App.Services;

/// <summary>Musique en cours via les contrôles média de Windows (Windows.Media.Control) — BM-07, WG-05.</summary>
internal sealed class MediaService
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;

    public NowPlaying? Current { get; private set; }

    public event EventHandler? Changed;

    public async Task StartAsync()
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _manager.CurrentSessionChanged += (_, _) => _ = AttachAsync();
        await AttachAsync();
    }

    private async Task AttachAsync()
    {
        if (_session is not null)
        {
            _session.MediaPropertiesChanged -= OnSessionChanged;
            _session.PlaybackInfoChanged -= OnSessionChanged;
        }
        _session = _manager?.GetCurrentSession();
        if (_session is not null)
        {
            _session.MediaPropertiesChanged += OnSessionChanged;
            _session.PlaybackInfoChanged += OnSessionChanged;
        }
        await ReadAsync();
    }

    private void OnSessionChanged(GlobalSystemMediaTransportControlsSession sender, object args) => _ = ReadAsync();

    private async Task ReadAsync()
    {
        NowPlaying? now = null;
        if (_session is not null)
        {
            var props = await _session.TryGetMediaPropertiesAsync();
            var playing = _session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var timeline = _session.GetTimelineProperties();
            var progress = timeline.EndTime > TimeSpan.Zero ? timeline.Position / timeline.EndTime : 0;
            now = new NowPlaying(props.Title, props.Artist, playing, await ReadArtworkAsync(props.Thumbnail), progress);
        }
        await _dispatcher.InvokeAsync(() =>
        {
            Current = now;
            Changed?.Invoke(this, EventArgs.Empty);
        });
    }

    private static async Task<byte[]?> ReadArtworkAsync(IRandomAccessStreamReference? reference)
    {
        if (reference is null) return null;
        using var stream = await reference.OpenReadAsync();
        using var reader = new DataReader(stream);
        await reader.LoadAsync((uint)stream.Size);
        var bytes = new byte[stream.Size];
        reader.ReadBytes(bytes);
        return bytes;
    }

    public async Task TogglePlayPauseAsync()
    {
        if (_session is not null) await _session.TryTogglePlayPauseAsync();
    }

    public async Task NextAsync()
    {
        if (_session is not null) await _session.TrySkipNextAsync();
    }

    public async Task PreviousAsync()
    {
        if (_session is not null) await _session.TrySkipPreviousAsync();
    }
}
