namespace Allegio.Services;

public sealed class UnavailableLightSensorService : ILightSensorService
{
    public bool IsAvailable => false;

    public float LightLevel => 0;

    public event EventHandler<float>? LightChanged
    {
        add { }
        remove { }
    }

    public void Start()
    {
    }

    public void Stop()
    {
    }
}
