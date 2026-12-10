namespace POCDotNetObservable.Basic;

/// <summary>
/// A hand-rolled <see cref="IObservable{T}"/> (the "provider" / "subject" in the
/// observer pattern) that pushes temperature readings to its observers.
/// </summary>
/// <remarks>
/// This deliberately uses nothing but the BCL interfaces so the moving parts of the
/// pattern are visible:
/// <list type="bullet">
///   <item><description><see cref="Subscribe"/> registers an observer and returns an <see cref="IDisposable"/> token.</description></item>
///   <item><description>Disposing the token unsubscribes the observer.</description></item>
///   <item><description><see cref="IObserver{T}.OnNext"/>, <see cref="IObserver{T}.OnError"/> and <see cref="IObserver{T}.OnCompleted"/> are the three notifications.</description></item>
/// </list>
/// The observer list is guarded by a lock and notifications iterate over a snapshot,
/// so an observer may safely unsubscribe itself (or others) while being notified.
/// </remarks>
public sealed class TemperatureMonitor : IObservable<Temperature>
{
    private readonly List<IObserver<Temperature>> _observers = [];
    private readonly Lock _gate = new();
    private bool _completed;
    private decimal? _lastDegrees;

    /// <summary>
    /// Gets the number of currently subscribed observers.
    /// </summary>
    public int ObserverCount
    {
        get
        {
            lock (_gate)
            {
                return _observers.Count;
            }
        }
    }

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<Temperature> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        lock (_gate)
        {
            if (_completed)
            {
                // The sequence is over: tell late subscribers straight away
                // instead of silently registering them.
                observer.OnCompleted();
                return EmptyDisposable.Instance;
            }

            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }

        return new Unsubscriber(this, observer);
    }

    /// <summary>
    /// Publishes a reading. Readings identical to the previous one are skipped.
    /// </summary>
    /// <param name="degrees">The temperature in degrees Celsius.</param>
    public void Publish(decimal degrees)
    {
        IObserver<Temperature>[] snapshot;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_completed, this);
            if (_lastDegrees == degrees)
            {
                return;
            }

            _lastDegrees = degrees;
            snapshot = [.. _observers];
        }

        var reading = new Temperature(degrees, DateTimeOffset.UtcNow);
        foreach (var observer in snapshot)
        {
            observer.OnNext(reading);
        }
    }

    /// <summary>
    /// Reports a sensor failure. In the observer contract this terminates the sequence.
    /// </summary>
    /// <param name="error">The failure.</param>
    public void Fail(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        foreach (var observer in Terminate())
        {
            observer.OnError(error);
        }
    }

    /// <summary>
    /// Signals that no more readings will be published.
    /// </summary>
    public void Complete()
    {
        foreach (var observer in Terminate())
        {
            observer.OnCompleted();
        }
    }

    private IObserver<Temperature>[] Terminate()
    {
        lock (_gate)
        {
            if (_completed)
            {
                return [];
            }

            _completed = true;
            IObserver<Temperature>[] snapshot = [.. _observers];
            _observers.Clear();
            return snapshot;
        }
    }

    private void Remove(IObserver<Temperature> observer)
    {
        lock (_gate)
        {
            _observers.Remove(observer);
        }
    }

    private sealed class Unsubscriber(TemperatureMonitor monitor, IObserver<Temperature> observer)
        : IDisposable
    {
        private TemperatureMonitor? _monitor = monitor;

        public void Dispose() => Interlocked.Exchange(ref _monitor, null)?.Remove(observer);
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static readonly EmptyDisposable Instance = new();

        public void Dispose() { }
    }
}
