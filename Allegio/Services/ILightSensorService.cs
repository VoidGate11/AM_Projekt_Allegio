public interface ILightSensorService
{
    bool IsAvailable { get; }
    float LightLevel { get; }
    void Start();
    void Stop();

    event EventHandler<float>? LightChanged;
}