namespace POCDotNetObservable.Basic;

/// <summary>
/// A single temperature reading emitted by <see cref="TemperatureMonitor"/>.
/// </summary>
/// <param name="Degrees">The temperature in degrees Celsius.</param>
/// <param name="Date">When the reading was taken.</param>
public readonly record struct Temperature(decimal Degrees, DateTimeOffset Date);
