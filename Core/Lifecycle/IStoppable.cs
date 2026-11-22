namespace SpaceBattle.Lib;

public interface IStoppable
{
    ICommandInjectable? ActiveCommand { get; set; }
    ICommand ReplacementCommand { get; }
}
