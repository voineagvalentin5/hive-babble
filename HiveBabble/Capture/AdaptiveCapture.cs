using System;
using System.Security.Cryptography;

namespace HiveBabble.Capture;

/// <summary>
/// Schedules exact full-frame checks more sparsely during idle periods.
/// No raw frame or approximate pixel sample is retained: even a one-byte
/// change in a captured frame invalidates its previous translation.
/// </summary>
public sealed class AdaptiveCapture
{
    const int MaxIdleMs = 1200;
    int _baseMs = 750, _unchanged;
    bool _enabled = true;
    string _hash = "";
    int _width, _height;

    public int IntervalMs
    {
        get
        {
            if (!_enabled || _baseMs >= MaxIdleMs || _unchanged < 3) return _baseMs;
            return Math.Min(MaxIdleMs, _unchanged < 6 ? _baseMs * 3 / 2 : _baseMs * 2);
        }
    }

    public void Configure(int intervalMs, bool enabled)
    {
        _baseMs = Math.Clamp(intervalMs, 100, 10000);
        _enabled = enabled;
        ResetCadence();
    }

    public void ResetCadence() => _unchanged = 0;

    public void Invalidate()
    {
        _hash = "";
        _width = _height = 0;
        ResetCadence();
    }

    public readonly record struct FrameCheck(string Hash, bool ShouldProcess);

    public FrameCheck Observe(ReadOnlySpan<byte> bgra, int width, int height, bool force = false)
    {
        string hash = Fingerprint(bgra);
        bool changed = force || width != _width || height != _height ||
                       !string.Equals(hash, _hash, StringComparison.Ordinal);
        if (changed)
        {
            _hash = hash; _width = width; _height = height;
            ResetCadence();
        }
        else if (_unchanged < 6) _unchanged++;
        return new(hash, changed);
    }

    public static string Fingerprint(ReadOnlySpan<byte> bgra) =>
        Convert.ToHexString(SHA256.HashData(bgra));
}
