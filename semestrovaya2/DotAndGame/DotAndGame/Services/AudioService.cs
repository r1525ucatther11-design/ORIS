#if MACCATALYST || IOS
using AVFoundation;
using Foundation;
#endif

namespace DotAndGame.Services;

public sealed class AudioService
{
    private object? _musicPlayer;
    private object? _sfxPlayer;

    public void PlayMusic(string fileName, float volume = 0.3f)
    {
#if MACCATALYST || IOS
        try
        {
            if (_musicPlayer is AVAudioPlayer old) { old.Stop(); old.Dispose(); }
            _musicPlayer = null;

            var baseName = System.IO.Path.GetFileNameWithoutExtension(fileName);
            var ext = System.IO.Path.GetExtension(fileName).TrimStart('.');
            var url = NSBundle.MainBundle.PathForResource(baseName, ext);
            if (url is null) return;

            var nsUrl = NSUrl.FromFilename(url);
            var player = AVAudioPlayer.FromUrl(nsUrl, out var err);
            if (player is null) return;

            player.NumberOfLoops = -1;
            player.Volume = volume;
            player.PrepareToPlay();
            player.Play();

            _musicPlayer = player;
        }
        catch { }
#endif
    }

    public void StopMusic()
    {
#if MACCATALYST || IOS
        try
        {
            if (_musicPlayer is AVAudioPlayer p) { p.Stop(); p.Dispose(); }
        }
        catch { }
        _musicPlayer = null;
#endif
    }

    public void PlaySfx(string fileName, float volume = 0.7f)
    {
#if MACCATALYST || IOS
        try
        {
            // Останавливаем предыдущий эффект, чтобы звуки не накладывались
            if (_sfxPlayer is AVAudioPlayer old) { old.Stop(); old.Dispose(); }
            _sfxPlayer = null;

            var baseName = System.IO.Path.GetFileNameWithoutExtension(fileName);
            var ext = System.IO.Path.GetExtension(fileName).TrimStart('.');
            var url = NSBundle.MainBundle.PathForResource(baseName, ext);
            if (url is null) return;

            var nsUrl = NSUrl.FromFilename(url);
            var player = AVAudioPlayer.FromUrl(nsUrl, out var err);
            if (player is null) return;

            player.Volume = volume;
            player.PrepareToPlay();
            player.Play();

            _sfxPlayer = player;
        }
        catch { }
#endif
    }
}
