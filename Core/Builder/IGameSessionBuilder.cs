namespace SpaceBattle.Lib;

public interface IGameSessionBuilder
{
    IGameSessionBuilder AddStep(string stepCommandKey);
    GameSessionResult Build(GameSessionBlueprint blueprint);
}
