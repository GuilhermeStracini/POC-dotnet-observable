namespace POCDotNetObservable.Basic;

/// <summary>
/// Demo 1: plain BCL <see cref="IObservable{T}"/> / <see cref="IObserver{T}"/> interaction,
/// including subscribing and unsubscribing.
/// </summary>
public static class BasicDemo
{
    /// <summary>
    /// Runs the demo.
    /// </summary>
    /// <param name="output">Where to write the demo output.</param>
    public static void Run(TextWriter output)
    {
        output.WriteLine("=== 1. Plain IObservable<T> / IObserver<T> (no Rx) ===");

        var monitor = new TemperatureMonitor();
        var kitchen = new TemperatureReporter("kitchen", output);
        var garage = new TemperatureReporter("garage", output);

        kitchen.Subscribe(monitor);
        garage.Subscribe(monitor);
        output.WriteLine($"observers: {monitor.ObserverCount}");

        monitor.Publish(20.5m);
        monitor.Publish(20.5m); // duplicate reading, skipped by the provider
        monitor.Publish(21.0m);

        garage.Unsubscribe();
        output.WriteLine($"observers: {monitor.ObserverCount}");

        monitor.Publish(22.3m); // only kitchen sees this
        monitor.Complete();

        output.WriteLine(
            $"kitchen received {kitchen.Received.Count}, garage received {garage.Received.Count}"
        );
        output.WriteLine();
    }
}
