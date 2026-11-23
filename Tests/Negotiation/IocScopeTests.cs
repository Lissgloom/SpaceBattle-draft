using System;
using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Infrastructure;
using Xunit;

namespace SpaceBattle.Tests.Negotiation;

public class IocScopeTests
{
    [Fact]
    public void Resolve_UnknownKey_Throws()
    {
        using var scope = IoC.NewScope();
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<object>("No.Such.Key"));
    }

    [Fact]
    public void Resolve_PassesArguments()
    {
        using var scope = IoC.NewScope();
        IoC.Register("Test.Sum", args => (int)args[0] + (int)args[1]);

        Assert.Equal(5, IoC.Resolve<int>("Test.Sum", 2, 3));
    }

    [Fact]
    public void ChildScope_SeesParent_ButDoesNotLeakToParent()
    {
        using var outer = IoC.NewScope();
        IoC.Register("Test.Outer", _ => "outer");

        using (var inner = IoC.NewScope())
        {
            IoC.Register("Test.Inner", _ => "inner");
            Assert.Equal("outer", IoC.Resolve<string>("Test.Outer"));
            Assert.Equal("inner", IoC.Resolve<string>("Test.Inner"));
        }

        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<string>("Test.Inner"));
        Assert.Equal("outer", IoC.Resolve<string>("Test.Outer"));
    }

    [Fact]
    public void ChildScope_Override_DoesNotChangeParent()
    {
        using var outer = IoC.NewScope();
        IoC.Register("Test.Value", _ => 1);

        using (var inner = IoC.NewScope())
        {
            IoC.Register("Test.Value", _ => 2);
            Assert.Equal(2, IoC.Resolve<int>("Test.Value"));
        }

        Assert.Equal(1, IoC.Resolve<int>("Test.Value"));
    }

    [Fact]
    public void Dispose_Twice_IsSafe()
    {
        var scope = IoC.NewScope();
        scope.Dispose();
        scope.Dispose();
    }

    [Fact]
    public void Scopes_AreIsolatedBetweenThreads()
    {
        using var scope = IoC.NewScope();
        IoC.Register("Test.Thread", _ => "main");

        var seenInOtherThread = true;
        var t = new System.Threading.Thread(() =>
        {
            try { IoC.Resolve<string>("Test.Thread"); }
            catch (KeyNotFoundException) { seenInOtherThread = false; }
        });
        t.Start();
        t.Join();

        Assert.False(seenInOtherThread);
    }

    [Fact]
    public void Register_EmptyKey_Throws()
    {
        using var scope = IoC.NewScope();
        Assert.Throws<ArgumentException>(() => IoC.Register(" ", _ => 1));
    }

    [Fact]
    public void Register_NullFactory_Throws()
    {
        using var scope = IoC.NewScope();
        Assert.Throws<ArgumentNullException>(() => IoC.Register("Test.Null", null!));
    }
}


