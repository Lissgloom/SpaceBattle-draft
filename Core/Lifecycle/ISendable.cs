namespace SpaceBattle.Lib;

public interface ISendable
{
    ICommand Command { get; }
    ICommandReceiver Receiver { get; }
}
