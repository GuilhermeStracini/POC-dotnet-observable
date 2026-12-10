using FluentAssertions;
using POCDotNetObservable.Pitfalls;

namespace POCDotNetObservable.Tests;

public class PitfallsDemoTests
{
    [Fact]
    public void HotSubject_ShouldNotReplayValuesToLateSubscriber() =>
        PitfallsDemo.HotSubjectLateSubscriber().Should().Equal(3);

    [Fact]
    public void ColdObservable_ShouldRunPerSubscriberUnlessShared()
    {
        var (plain, shared) = PitfallsDemo.ColdObservableSideEffects();

        plain.Should().Be(2);
        shared.Should().Be(1);
    }

    [Fact]
    public void ForgottenSubscription_ShouldKeepObserverAliveAndReceiving()
    {
        var (received, alive) = PitfallsDemo.ForgottenSubscriptionKeepsObserverAlive();

        received.Should().Be(2);
        alive.Should().BeTrue();
    }

    [Fact]
    public void OnError_ShouldTerminateSequence() =>
        PitfallsDemo.ErrorTerminatesSequence().Should().Be(1);

    [Fact]
    public void MissingOnErrorHandler_ShouldRethrowOnProducer() =>
        PitfallsDemo.UnhandledOnErrorThrows().Should().BeTrue();

    [Fact]
    public void ObserverException_ShouldPropagateToProducer() =>
        PitfallsDemo.ObserverExceptionReachesProducer().Should().BeTrue();

    [Fact]
    public void Run_ShouldWriteEveryPitfall()
    {
        using var writer = new StringWriter();

        PitfallsDemo.Run(writer);

        var output = writer.ToString();
        foreach (var tag in new[] { "[hot]", "[cold]", "[leak]", "[error]", "[sync]" })
        {
            output.Should().Contain(tag);
        }
    }
}
