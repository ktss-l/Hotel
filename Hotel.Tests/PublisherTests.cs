using Hotel.Core.Events;
using Xunit;

namespace Hotel.Tests;

public class PublisherTests
{
    [Fact]
    public void Notify_FailingHandler_DoesNotStopOthers()
    {
        var spy = new SpyLogService();
        var publisher = new Publisher(spy);
        var calls = new List<string>();

        publisher.OnNotify += m => calls.Add("first:" + m);
        publisher.OnNotify += _ => throw new InvalidOperationException("boom");
        publisher.OnNotify += m => calls.Add("third:" + m);

        int failed = publisher.Notify("hi");

        Assert.Equal(1, failed);
        Assert.Equal(new[] { "first:hi", "third:hi" }, calls);
        Assert.Single(spy.Errors);
    }

    [Fact]
    public void Unsubscribe_StopsReceivingEvents()
    {
        var publisher = new Publisher();
        int count = 0;
        MyHandler handler = _ => count++;

        publisher.OnNotify += handler;
        publisher.Notify("1");
        publisher.OnNotify -= handler;
        publisher.Notify("2");

        Assert.Equal(1, count);
    }

    [Fact]
    public void RaiseData_PassesSenderAndEventArgs()
    {
        var publisher = new Publisher();
        object? sender = null;
        DataEventArgs? received = null;

        publisher.DataReceived += (s, e) => { sender = s; received = e; };
        publisher.RaiseData("payload");

        Assert.Same(publisher, sender);
        Assert.Equal("payload", received!.Data);
    }

    [Fact]
    public void RaiseData_FailingHandler_DoesNotStopOthers()
    {
        var publisher = new Publisher(new SpyLogService());
        bool secondCalled = false;

        publisher.DataReceived += (_, _) => throw new InvalidOperationException("boom");
        publisher.DataReceived += (_, _) => secondCalled = true;

        Assert.Equal(1, publisher.RaiseData("x"));
        Assert.True(secondCalled);
    }

    [Fact]
    public void NoSubscribers_DoesNothing()
    {
        var publisher = new Publisher();

        Assert.Equal(0, publisher.Notify("x"));
        Assert.Equal(0, publisher.RaiseData("x"));
    }
}
