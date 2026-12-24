using SpaceBattle.Lib;
using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace SpaceBattle.Tests;

public class RegisterIoCDependencyAutoAdapterCommandTests : IocFixture
{
    [Theory]
    [InlineData(AutoAdapterConflictPolicy.FailOnConflict)]
    [InlineData(AutoAdapterConflictPolicy.SkipExisting)]
    [InlineData(AutoAdapterConflictPolicy.Overwrite)]
    public void FrozenScopeRejectsAllPoliciesWithoutPartialWrites(AutoAdapterConflictPolicy policy)
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        var manual = new EmptyCommand();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.AdapterTestMove", _ => manual).Execute();
        scope.Freeze();
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([], policy);
        Assert.Equal("The scope is frozen.", Assert.Throws<InvalidOperationException>(() => registrar.Register([
            new(typeof(AdapterTestMoveCommand), typeof(IMoving))])).Message);
        Assert.False(scope.ContainsLocalKey("Adapters.IMoving"));
        Assert.Same(manual, IoC.Resolve<ICommand>("Commands.AdapterTestMove"));
        if (policy == AutoAdapterConflictPolicy.SkipExisting)
            Assert.Throws<InvalidOperationException>(registrar.Execute);
    }

    [Fact]
    public void FactoriesRejectBadTargetsBeforeCallingManualAdapter()
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([], AutoAdapterConflictPolicy.SkipExisting);
        Assert.Throws<ArgumentNullException>(() => registrar.Register(null!));
        Assert.Throws<ArgumentNullException>(() => registrar.Register([null!]));
        var descriptor = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        var scoped = IoC.Resolve<Scope>("Scopes.Current");
        IoC.Resolve<ICommand>("IoC.Register", descriptor.QualifiedAdapterDependencyName,
            _ => throw new InvalidOperationException("Adapter must not run.")).Execute();
        registrar.Register([descriptor]);
        Assert.True(scoped.ContainsLocalKey(descriptor.CommandDependencyName));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(descriptor.CommandDependencyName));
        Assert.Throws<ArgumentNullException>(() => IoC.Resolve<ICommand>(descriptor.CommandDependencyName, (object)null!));
        Assert.Throws<ArgumentException>(() => IoC.Resolve<ICommand>(descriptor.CommandDependencyName, 42));
        Assert.Throws<ArgumentNullException>(() => CommandRegistrationDescriptor.RequireItem(null!));
    }

    [Fact]
    public async Task ConcurrentSkipExistingDoesNotLoseManualOrGeneratedRegistrations()
    {
        var scope = IoC.Resolve<Scope>("Scopes.Current");
        var manual = new EmptyCommand();
        var descriptor = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([], AutoAdapterConflictPolicy.SkipExisting);
        using var barrier = new Barrier(2);
        var producer = Task.Run(() => new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5)));
            IoC.Resolve<ICommand>("IoC.Register", descriptor.CommandDependencyName, _ => manual).Execute();
        }), scope).Execute());
        Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(5)));
        registrar.Register([descriptor]);
        await producer.WaitAsync(TimeSpan.FromSeconds(5));
        new InSeparateScopeCommand(new ActionCommand(() =>
        {
            Assert.Same(manual, IoC.Resolve<ICommand>(descriptor.CommandDependencyName));
            Assert.Same(manual, IoC.Resolve<ICommand>(descriptor.QualifiedCommandDependencyName, new GameItem()));
        }), scope).Execute();
        Assert.True(scope.ContainsLocalKey(descriptor.QualifiedAdapterDependencyName));
        Assert.True(scope.ContainsLocalKey(descriptor.AdapterDependencyName));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShortManualAdapterDrivesBothCommandKeysInEitherRegistrationOrder(bool manualFirst)
    {
        var moving = new Moq.Mock<IMoving>();
        moving.SetupGet(x => x.Position).Returns(new Point(2, 3));
        moving.SetupGet(x => x.Velocity).Returns(new Vector(5, 7));
        var descriptor = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        void Manual() => IoC.Resolve<ICommand>("IoC.Register", descriptor.AdapterDependencyName, (object[] _) => moving.Object).Execute();
        if (manualFirst) Manual();
        new RegisterIoCDependencyAutoAdapterCommand([], AutoAdapterConflictPolicy.SkipExisting).Register([descriptor]);
        if (!manualFirst) Manual();
        var item = new GameItem();
        Assert.Same(moving.Object, IoC.Resolve<IMoving>(descriptor.QualifiedAdapterDependencyName, item));
        IoC.Resolve<ICommand>(descriptor.CommandDependencyName, item).Execute();
        IoC.Resolve<ICommand>(descriptor.QualifiedCommandDependencyName, item).Execute();
        moving.VerifySet(x => x.Position = new Point(7, 10), Moq.Times.Exactly(2));
    }

    [Fact]
    public void StrictPolicyRejectsAnExistingManualPairWithoutPublishingAliases()
    {
        var descriptor = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        var manual = new EmptyCommand();
        var moving = new Moq.Mock<IMoving>().Object;
        IoC.Resolve<ICommand>("IoC.Register", descriptor.CommandDependencyName, _ => manual).Execute();
        IoC.Resolve<ICommand>("IoC.Register", descriptor.AdapterDependencyName, _ => moving).Execute();
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([]);
        Assert.Throws<InvalidOperationException>(() => registrar.Register([descriptor]));
        Assert.Same(manual, IoC.Resolve<ICommand>(descriptor.CommandDependencyName));
        Assert.Same(moving, IoC.Resolve<IMoving>(descriptor.AdapterDependencyName));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>(descriptor.QualifiedCommandDependencyName));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<IMoving>(descriptor.QualifiedAdapterDependencyName));
    }

    [Fact]
    public void DiscoveryLeavesExplicitlyExcludedCommandsToTheHost()
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestMoveCommand).Assembly],
            includeCommand: type => type != typeof(AdapterTestMoveCommand));
        var manual = new EmptyCommand();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.AdapterTestMove", _ => manual).Execute();
        registrar.Execute();
        Assert.Same(manual, IoC.Resolve<ICommand>("Commands.AdapterTestMove"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Commands.SpaceBattle_Tests_AdapterTestMoveCommand"));
        Assert.IsType<AdapterTestRotateCommand>(IoC.Resolve<ICommand>("Commands.AdapterTestRotate", new GameItem()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShortManualCommandDrivesBothKeysInEitherRegistrationOrder(bool manualFirst)
    {
        var descriptor = new CommandRegistrationDescriptor(typeof(AdapterTestMoveCommand), typeof(IMoving));
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([], AutoAdapterConflictPolicy.SkipExisting);
        var manual = new EmptyCommand();
        void Manual() => IoC.Resolve<ICommand>("IoC.Register", descriptor.CommandDependencyName, _ => manual).Execute();
        if (manualFirst) Manual();
        registrar.Register([descriptor]);
        if (!manualFirst) Manual();
        Assert.Same(manual, IoC.Resolve<ICommand>(descriptor.CommandDependencyName));
        Assert.Same(manual, IoC.Resolve<ICommand>(descriptor.QualifiedCommandDependencyName));
    }

    [Fact]
    public void AdapterCommandsFollowSharedArchitectureContract()
    {
        ArchitectureContractAssert.NoGlobalMutableState(typeof(ICommand).Assembly);
        ArchitectureContractAssert.GameCommand<AdapterTestMoveCommand>();
    }
    [Theory]
    [InlineData(AutoAdapterConflictPolicy.SkipExisting)]
    [InlineData(AutoAdapterConflictPolicy.Overwrite)]
    public void ExplicitPolicyKeepsOrReplacesManualRegistrationWithoutInvokingIt(AutoAdapterConflictPolicy policy)
    {
        int resolutions = 0;
        var manual = new EmptyCommand();
        IoC.Resolve<ICommand>("IoC.Register", "Commands.AdapterTestRotate", (object[] _) => { resolutions++; return manual; }).Execute();
        new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly], policy).Execute();
        Assert.Equal(0, resolutions);
        var item = new GameItem();
        var command = IoC.Resolve<ICommand>("Commands.AdapterTestRotate", item);
        if (policy == AutoAdapterConflictPolicy.SkipExisting) Assert.Same(manual, command);
        else Assert.IsType<AdapterTestRotateCommand>(command);
        Assert.IsType<AdapterTestMoveCommand>(IoC.Resolve<ICommand>("Commands.AdapterTestMove", item));
    }

    [Theory]
    [InlineData(typeof(IUnsupportedAdapterEvent))]
    [InlineData(typeof(IUnsupportedAdapterIndexer))]
    [InlineData(typeof(IUnsupportedAdapterGeneric))]
    [InlineData(typeof(IUnsupportedAdapterMethod))]
    public void InvalidExplicitMemberAbortsEntirePlan(Type contract)
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand();
        Assert.Throws<NotSupportedException>(() => registrar.Register([
            new(typeof(AdapterTestMoveCommand), typeof(IMoving)),
            new(typeof(AdapterTestRotateCommand), contract)]));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Commands.AdapterTestMove", new GameItem()));
    }

    public interface IUnsupportedAdapterEvent { event Action Changed; }
    public interface IUnsupportedAdapterIndexer { int this[int index] { get; } }
    public interface IUnsupportedAdapterGeneric { T Get<T>(); }
    public interface IUnsupportedAdapterMethod { int Get(); }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenAssembliesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCDependencyAutoAdapterCommand(null!));
        Assert.Throws<ArgumentNullException>(() => new RegisterIoCDependencyAutoAdapterCommand([null!]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegisterIoCDependencyAutoAdapterCommand([], (AutoAdapterConflictPolicy)42));
    }

    [Fact]
    public void DiscoverCommands_FindsOnlyEligibleCommandsWithSingleInterfaceConstructor()
    {
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]);
        var discovered = registrar.DiscoverCommands();

        Assert.Contains(discovered, d =>
            d.CommandType == typeof(AdapterTestMoveCommand) &&
            d.CommandDependencyName == "Commands.AdapterTestMove" &&
            d.AdapterDependencyName == "Adapters.IMoving");

        Assert.Contains(discovered, d =>
            d.CommandType == typeof(AdapterTestRotateCommand) &&
            d.CommandDependencyName == "Commands.AdapterTestRotate" &&
            d.AdapterDependencyName == "Adapters.IRotating");

        Assert.DoesNotContain(discovered, d => d.CommandType == typeof(MacroCommand));
        Assert.DoesNotContain(discovered, d => d.CommandType == typeof(EmptyCommand));
        Assert.DoesNotContain(discovered, d => d.CommandType == typeof(InSeparateScopeCommand));
    }

    [Fact]
    public void Execute_RegistersCompiledAdapterAndCommandStrategies_EndToEnd()
    {
        var item = new GameItem();
        item.SetProperty("Angle", new Angle(1));
        item.SetProperty("AngularVelocity", new Angle(2));

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Angle",
            (object[] args) => ((IGameItem)args[0]).GetProperty("Angle")).Execute();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.Angle.Set",
            (object[] args) =>
            {
                var target = (IGameItem)args[0];
                var value = args[1];
                return new DelegateCommand(() => target.SetProperty("Angle", value));
            }).Execute();

        IoC.Resolve<SpaceBattle.Lib.ICommand>(
            "IoC.Register",
            "Properties.AngularVelocity",
            (object[] args) => ((IGameItem)args[0]).GetProperty("AngularVelocity")).Execute();

        new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]).Execute();

        var adapter = IoC.Resolve<IRotating>("Adapters.IRotating", item);
        Assert.NotNull(adapter);

        var rotateCmd = IoC.Resolve<SpaceBattle.Lib.ICommand>("Commands.AdapterTestRotate", item);
        Assert.IsType<AdapterTestRotateCommand>(rotateCmd);

        rotateCmd.Execute();

        Assert.Equal(new Angle(3), item.GetProperty("Angle"));

        IoC.Resolve<ICommand>("Commands.SpaceBattle_Tests_AdapterTestRotateCommand", item).Execute();
        Assert.Equal(new Angle(5), item.GetProperty("Angle"));
    }

    [Fact]
    public void RegisteringWithAnExistingLocalKeyLeavesEntirePlanUnpublished()
    {
        IoC.Resolve<ICommand>("IoC.Register", "Commands.AdapterTestRotate", _ => 42).Execute();
        var registrar = new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]);
        Assert.Throws<InvalidOperationException>(registrar.Execute);
        Assert.Equal(42, IoC.Resolve<int>("Commands.AdapterTestRotate"));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Commands.AdapterTestMove", new GameItem()));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<IRotating>("Adapters.IRotating", new GameItem()));
    }

    [Fact]
    public void InheritedPropertiesAndSharedAdapterAreRegisteredOnlyOnce()
    {
        var assembly = typeof(AdapterTestDerivedCommand).Assembly;
        new RegisterIoCDependencyAutoAdapterCommand([assembly, assembly]).Execute();
        IoC.Resolve<ICommand>("IoC.Register", "Properties.Value", _ => 7).Execute();
        var item = new GameItem();
        IoC.Resolve<ICommand>("Commands.AdapterTestDerived", item).Execute();
        IoC.Resolve<ICommand>("Commands.AdapterTestShared", item).Execute();
        Assert.Equal(7, IoC.Resolve<IAdapterTestDerived>("Adapters.SpaceBattle_Tests_IAdapterTestDerivedAdapter", item).Value);
    }

    [Fact]
    public void AmbiguousShortCommandNameRejectsEntirePlan()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("AdapterCollisionCases"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("Commands");
        foreach (var name in new[] { "First.ClashCommand", "Second.ClashCommand" })
        {
            var command = module.DefineType(name, TypeAttributes.Public, typeof(AdapterCollisionCommandBase));
            var constructor = command.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, [typeof(IMoving)]);
            var il = constructor.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(AdapterCollisionCommandBase).GetConstructor(Type.EmptyTypes)!);
            il.Emit(OpCodes.Ret);
            command.CreateType();
        }

        var registrar = new RegisterIoCDependencyAutoAdapterCommand([assembly]);
        var error = Assert.Throws<InvalidOperationException>(registrar.Execute);
        Assert.Contains("Commands.Clash", error.Message);
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<ICommand>("Commands.First_ClashCommand", new GameItem()));
        Assert.Throws<KeyNotFoundException>(() => IoC.Resolve<IMoving>("Adapters.IMoving", new GameItem()));
    }

    public abstract class AdapterCollisionCommandBase : ICommand
    {
        public AdapterCollisionCommandBase() { }
        public void Execute() { }
    }

    [Fact]
    public void RegisteredAdapterStrategy_Throws_WhenItemArgumentMissing()
    {
        new RegisterIoCDependencyAutoAdapterCommand([typeof(AdapterTestRotateCommand).Assembly]).Execute();

        Assert.Throws<ArgumentException>(
            () => IoC.Resolve<IRotating>("Adapters.IRotating"));
    }

    private sealed class DelegateCommand(Action action) : SpaceBattle.Lib.ICommand
    {
        public void Execute() => action();
    }
}
