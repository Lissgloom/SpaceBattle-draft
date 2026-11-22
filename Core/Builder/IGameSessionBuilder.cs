namespace SpaceBattle.Lib;

public interface IGameSessionBuilder
{
    IGameSessionBuilder AddStep(string stepCommandKey);
    IGameSessionContext Build(GameSessionBlueprint blueprint);
}
