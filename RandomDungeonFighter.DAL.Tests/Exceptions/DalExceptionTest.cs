using RandomDungeonFighter.DAL.Exceptions;

namespace RandomDungeonFighter.DAL.Tests.Exceptions;

[TestFixture]
public sealed class DalExceptionTest
{
    [Test]
    public void Constructor_message_is_preserved()
    {
        var ex = new DalException("persistence failed");
        Assert.That(ex.Message, Is.EqualTo("persistence failed"));
    }

    [Test]
    public void Constructor_inner_exception_is_preserved()
    {
        var inner = new InvalidOperationException("inner");
        var ex = new DalException("outer", inner);
        Assert.Multiple(() =>
        {
            Assert.That(ex.Message, Is.EqualTo("outer"));
            Assert.That(ex.InnerException, Is.SameAs(inner));
        });
    }
}
