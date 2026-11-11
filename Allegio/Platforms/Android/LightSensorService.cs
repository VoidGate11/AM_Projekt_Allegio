
using Android.Content;
using Android.Hardware;

namespace Allegio.Platforms.Android;

public class LightSensorService : Java.Lang.Object,
    ISensorEventListener, ILightSensorService
{
    private readonly SensorManager _sensorManager;
    private readonly Sensor? _lightSensor;

    private bool _isRunning;

    public float LightLevel { get; private set; }

    public bool IsAvailable => _lightSensor != null;

    public event EventHandler<float>? LightChanged;

    public LightSensorService()
    {
        _sensorManager = (SensorManager)
            global::Android.App.Application.Context
                .GetSystemService(Context.SensorService)!;

        _lightSensor = _sensorManager.GetDefaultSensor(
            SensorType.Light);
    }

    public void Start()
    {
        if (_isRunning || _lightSensor == null)
            return;

        _isRunning = _sensorManager.RegisterListener(
            this,
            _lightSensor,
            SensorDelay.Normal);
    }

    public void Stop()
    {
        if (!_isRunning)
            return;

        _sensorManager.UnregisterListener(this);
        _isRunning = false;
    }

    public void OnSensorChanged(SensorEvent? e)
    {
        if (!_isRunning || e?.Values == null)
            return;

        float lux = e.Values[0];

        LightLevel = lux;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_isRunning)
                LightChanged?.Invoke(this, lux);
        });
    }

    public void OnAccuracyChanged(
        Sensor? sensor,
        SensorStatus accuracy)
    {
    }
}
