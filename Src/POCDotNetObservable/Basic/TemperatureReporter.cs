namespace POCDotNetObservable.Basic;

/// <summary>
/// A hand-rolled <see cref="IObserver{T}"/> that writes every notification it
/// receives to a <see cref="TextWriter"/> and keeps a copy for inspection.
/// </summary>
/// <param name="name">A display name used as a prefix in the output.</param>
/// <param name="output">Where to write notifications.</param>
public sealed class TemperatureReporter(string name, TextWriter output) : IObserver<Temperature>
{
    private IDisposable? _subscription;

    /// <summary>
    /// Gets the readings received so far.
    /// </summary>
    public List<Temperature> Received { get; } = [];

    /// <summary>
    /// Gets a value indicating whether <see cref="OnCompleted"/> was received.
    /// </summary>
    public bool IsCompleted { get; private set; }

    /// <summary>
    /// Gets the error received through <see cref="OnError"/>, if any.
    /// </summary>
    public Exception? Error { get; private set; }

    /// <summary>
    /// Subscribes to a provider, keeping the token so <see cref="Unsubscribe"/> can be called later.
    /// </summary>
    /// <param name="provider">The provider to observe.</param>
    public void Subscribe(IObservable<Temperature> provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _subscription = provider.Subscribe(this);
    }

    /// <summary>
    /// Stops receiving notifications by disposing the subscription token.
    /// </summary>
    public void Unsubscribe()
    {
        _subscription?.Dispose();
        _subscription = null;
        output.WriteLine($"[{name}] unsubscribed");
    }

    /// <inheritdoc />
    public void OnNext(Temperature value)
    {
        Received.Add(value);
        output.WriteLine($"[{name}] {value.Degrees:0.0} °C");
    }

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        Error = error;
        output.WriteLine($"[{name}] error: {error.Message}");
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        IsCompleted = true;
        output.WriteLine($"[{name}] completed");
    }
}
