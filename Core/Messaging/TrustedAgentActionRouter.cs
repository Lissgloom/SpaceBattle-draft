namespace SpaceBattle.Lib;

// Constructed by the host for an authenticated session, not from the incoming message.
public sealed class TrustedAgentActionRouter : IAgentActionRouter
{
    private readonly string _gameId;
    private readonly string _agentId;
    private readonly IGenerationValidator _generations;
    private readonly ICommandReceiver _receiver;
    private readonly IReadOnlyDictionary<string, Func<AgentActionMessage, ICommand>> _actions;

    public TrustedAgentActionRouter(string gameId, string agentId, IGenerationValidator generations,
        ICommandReceiver receiver, IReadOnlyDictionary<string, Func<AgentActionMessage, ICommand>> actions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameId);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);
        ArgumentNullException.ThrowIfNull(generations);
        ArgumentNullException.ThrowIfNull(receiver);
        ArgumentNullException.ThrowIfNull(actions);
        var snapshot = new Dictionary<string, Func<AgentActionMessage, ICommand>>(StringComparer.Ordinal);
        foreach (var (name, factory) in actions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(factory);
            snapshot.Add(name, factory);
        }

        _gameId = gameId;
        _agentId = agentId;
        _generations = generations;
        _receiver = receiver;
        _actions = snapshot;
    }

    public void Route(AgentActionMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!StringComparer.Ordinal.Equals(_gameId, message.GameId) ||
            !StringComparer.Ordinal.Equals(_agentId, message.AgentId) ||
            !_actions.TryGetValue(message.CommandKey, out var factory))
            throw new UnauthorizedAccessException("The session cannot route this action.");

        // Capture arguments before crossing the queue boundary. Build the action in the worker's scope.
        var arguments = message.Arguments.ToDictionary(pair => pair.Key, pair => pair.Value.Clone(), StringComparer.Ordinal);
        var snapshot = message with { Arguments = new System.Collections.ObjectModel.ReadOnlyDictionary<string, System.Text.Json.JsonElement>(arguments) };
        _receiver.Receive(new ActionCommand(() => _generations.RunIfCurrent(_gameId, snapshot.Generation, () =>
        {
            var command = factory(snapshot) ?? throw new InvalidOperationException("The action factory returned no command.");
            command.Execute();
            return true;
        })));
    }
}