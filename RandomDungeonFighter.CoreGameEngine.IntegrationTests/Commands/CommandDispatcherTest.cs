using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Commands;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Commands;

[TestFixture]
public sealed class CommandDispatcherTest
{
    private CommandDispatcher _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new CommandDispatcher();
    }

    // ── Dispatch (untyped) ───────────────────────────────────────

    [Test]
    public void Dispatch_registeredCommand_routesToHandler()
    {
        var handled = false;
        _sut.Register<TestCommand>(_ =>
        {
            handled = true;
            return new TestResult(true, null);
        });

        _sut.Dispatch(new TestCommand("payload"));

        Assert.That(handled, Is.True);
    }

    [Test]
    public void Dispatch_registeredCommand_returnsHandlerResult()
    {
        _sut.Register<TestCommand>(_ => new TestResult(true, "ok"));

        var result = _sut.Dispatch(new TestCommand("x"));

        Assert.That(result.Success, Is.True);
        Assert.That(result.Error, Is.EqualTo("ok"));
    }

    [Test]
    public void Dispatch_unregisteredCommand_throwsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _sut.Dispatch(new TestCommand("x")));
    }

    [Test]
    public void Dispatch_passesSameCommandInstanceToHandler()
    {
        TestCommand? received = null;
        var cmd = new TestCommand("hello");
        _sut.Register<TestCommand>(c => { received = c; return new TestResult(true, null); });

        _sut.Dispatch(cmd);

        Assert.That(received, Is.SameAs(cmd));
    }

    // ── Dispatch<TResult> (typed) ────────────────────────────────

    [Test]
    public void DispatchTyped_returnsStronglyTypedResult()
    {
        _sut.Register<TestCommand>(_ => new TestResult(false, "typed-error"));

        var result = _sut.Dispatch<TestResult>(new TestCommand("x"));

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error, Is.EqualTo("typed-error"));
    }

    [Test]
    public void DispatchTyped_unregisteredCommand_throwsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _sut.Dispatch<TestResult>(new TestCommand("x")));
    }

    // ── Re-registration ──────────────────────────────────────────

    [Test]
    public void Register_secondRegistration_overridesPreviousHandler()
    {
        _sut.Register<TestCommand>(_ => new TestResult(false, "first"));
        _sut.Register<TestCommand>(_ => new TestResult(true, "second"));

        var result = _sut.Dispatch(new TestCommand("x"));

        Assert.That(result.Success, Is.True);
        Assert.That(result.Error, Is.EqualTo("second"));
    }

    // ── Multiple command types ───────────────────────────────────

    [Test]
    public void Dispatch_multipleCommandTypes_routesToCorrectHandler()
    {
        _sut.Register<TestCommand>(_ => new TestResult(true, "TestCommand"));
        _sut.Register<OtherTestCommand>(_ => new TestResult(false, "OtherTestCommand"));

        var r1 = _sut.Dispatch(new TestCommand("a"));
        var r2 = _sut.Dispatch(new OtherTestCommand(42));

        Assert.That(r1.Error, Is.EqualTo("TestCommand"));
        Assert.That(r2.Error, Is.EqualTo("OtherTestCommand"));
    }

    // ── Nested types ─────────────────────────────────────────────

    private sealed record TestCommand(string Payload) : ICommand;
    private sealed record OtherTestCommand(int Value) : ICommand;
    private sealed record TestResult(bool Success, string? Error) : ICommandResult;
}
