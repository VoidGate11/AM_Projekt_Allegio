using System.Collections.Generic;

namespace Allegio.Services;

public sealed class LightThemeService
{
    private const float DarkThresholdLux = 30f;
    private const float LightThresholdLux = 70f;
    private const int SampleWindowSize = 5;
    private static readonly TimeSpan StableDuration = TimeSpan.FromSeconds(2.5);

    private readonly ILightSensorService _lightSensor;
    private readonly HashSet<ContentPage> _activePages = new();
    private readonly Queue<float> _recentReadings = new();
    private readonly object _readingLock = new();

    private DateTimeOffset? _candidateSince;
    private bool? _candidateIsDark;
    private bool _isDark;

    public LightThemeService(ILightSensorService lightSensor)
    {
        _lightSensor = lightSensor;
        _lightSensor.LightChanged += OnLightChanged;
    }

    public void ActivatePage(ContentPage page)
    {
        if (!_activePages.Add(page))
            return;

        if (_activePages.Count == 1)
        {
            lock (_readingLock)
            {
                _recentReadings.Clear();
                _candidateIsDark = null;
                _candidateSince = null;
            }
        }

        ApplyTheme();

        if (_activePages.Count == 1)
            _lightSensor.Start();
    }

    public void DeactivatePage(ContentPage page)
    {
        if (!_activePages.Remove(page))
            return;

        if (_activePages.Count == 0)
            _lightSensor.Stop();
    }

    private void OnLightChanged(object? sender, float lux)
    {
        if (float.IsNaN(lux) || float.IsInfinity(lux) || lux < 0)
            return;

        bool themeChanged = false;

        lock (_readingLock)
        {
            _recentReadings.Enqueue(lux);
            if (_recentReadings.Count > SampleWindowSize)
                _recentReadings.Dequeue();

            float averageLux = _recentReadings.Average();
            bool? candidate = _isDark
                ? averageLux >= LightThresholdLux ? false : null
                : averageLux <= DarkThresholdLux ? true : null;

            if (candidate is null)
            {
                _candidateIsDark = null;
                _candidateSince = null;
                return;
            }

            if (_candidateIsDark != candidate)
            {
                _candidateIsDark = candidate;
                _candidateSince = DateTimeOffset.UtcNow;
                return;
            }

            if (_candidateSince is not null &&
                DateTimeOffset.UtcNow - _candidateSince >= StableDuration)
            {
                _isDark = candidate.Value;
                _candidateIsDark = null;
                _candidateSince = null;
                themeChanged = true;
            }
        }

        if (themeChanged)
            MainThread.BeginInvokeOnMainThread(ApplyTheme);
    }

    private void ApplyTheme()
    {
        var background = _isDark ? Colors.Black : Colors.White;
        var foreground = _isDark ? Colors.White : Colors.Black;

        if (Application.Current is not null)
        {
            Application.Current.Resources["SensorPageBackgroundColor"] = background;
            Application.Current.Resources["SensorPageTextColor"] = foreground;
        }
    }
}
