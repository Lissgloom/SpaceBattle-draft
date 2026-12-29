namespace SpaceBattle.Lib;

public interface IStartable
{
    ICommand RepeatableCommand { get; }
    ICommandInjectable Injectable { get; }
    ICommand QueuedCommand { get; }
    ICommandReceiver Receiver { get; }
    ICommandInjectable? ActiveCommand { get; set; }
}
