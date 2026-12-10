using FluentAssertions;
using POCDotNetObservable.Basic;

namespace POCDotNetObservable.Tests;

public class TemperatureMonitorTests
{
    private readonly TemperatureMonitor _monitor = new();

    [Fact]
    public void Subscribe_ShouldDeliverPublishedReadings()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        reporter.Subscribe(_monitor);

        _monitor.Publish(10m);
        _monitor.Publish(11m);

        reporter.Received.Select(t => t.Degrees).Should().Equal(10m, 11m);
    }

    [Fact]
    public void Publish_ShouldSkipDuplicateConsecutiveReadings()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        reporter.Subscribe(_monitor);

        _monitor.Publish(10m);
        _monitor.Publish(10m);

        reporter.Received.Should().ContainSingle();
    }

    [Fact]
    public void Unsubscribe_ShouldStopNotificationsAndRemoveObserver()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        reporter.Subscribe(_monitor);
        _monitor.Publish(10m);

        reporter.Unsubscribe();
        _monitor.Publish(20m);

        reporter.Received.Should().ContainSingle();
        _monitor.ObserverCount.Should().Be(0);
    }

    [Fact]
    public void DisposingTokenTwice_ShouldBeHarmless()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        var token = _monitor.Subscribe(reporter);

        token.Dispose();
        var act = token.Dispose;

        act.Should().NotThrow();
        _monitor.ObserverCount.Should().Be(0);
    }

    [Fact]
    public void Subscribe_SameObserverTwice_ShouldRegisterOnce()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        _monitor.Subscribe(reporter);
        _monitor.Subscribe(reporter);

        _monitor.Publish(1m);

        _monitor.ObserverCount.Should().Be(1);
        reporter.Received.Should().ContainSingle();
    }

    [Fact]
    public void Complete_ShouldNotifyObserversAndClearThem()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        reporter.Subscribe(_monitor);

        _monitor.Complete();

        reporter.IsCompleted.Should().BeTrue();
        _monitor.ObserverCount.Should().Be(0);
    }

    [Fact]
    public void Subscribe_AfterComplete_ShouldCompleteImmediately()
    {
        _monitor.Complete();
        var reporter = new TemperatureReporter("late", TextWriter.Null);

        reporter.Subscribe(_monitor);

        reporter.IsCompleted.Should().BeTrue();
        _monitor.ObserverCount.Should().Be(0);
    }

    [Fact]
    public void Publish_AfterComplete_ShouldThrow()
    {
        _monitor.Complete();

        var act = () => _monitor.Publish(1m);

        act.Should().Throw<ObjectDisposedException>();
    }

    [Fact]
    public void Fail_ShouldDeliverErrorOnlyOnce()
    {
        var reporter = new TemperatureReporter("test", TextWriter.Null);
        reporter.Subscribe(_monitor);
        var error = new InvalidOperationException("sensor offline");

        _monitor.Fail(error);
        _monitor.Complete(); // already terminated, no-op

        reporter.Error.Should().BeSameAs(error);
        reporter.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public void Observer_UnsubscribingDuringNotification_ShouldNotBreakIteration()
    {
        IDisposable? token = null;
        var selfRemoving = new DelegateObserver(_ => token?.Dispose());
        var other = new TemperatureReporter("other", TextWriter.Null);
        token = _monitor.Subscribe(selfRemoving);
        other.Subscribe(_monitor);

        var act = () => _monitor.Publish(5m);

        act.Should().NotThrow();
        other.Received.Should().ContainSingle();
        _monitor.ObserverCount.Should().Be(1);
    }

    [Fact]
    public void BasicDemo_ShouldShowUnsubscribedObserverMissingLaterReadings()
    {
        using var writer = new StringWriter();

        BasicDemo.Run(writer);

        writer.ToString().Should().Contain("kitchen received 3, garage received 2");
    }

    private sealed class DelegateObserver(Action<Temperature> onNext) : IObserver<Temperature>
    {
        public void OnNext(Temperature value) => onNext(value);

        public void OnError(Exception error) { }

        public void OnCompleted() { }
    }
}
