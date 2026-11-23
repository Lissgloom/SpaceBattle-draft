namespace SpaceBattle.Lib;
public interface IIoc
{
    T Resolve<T>(string key, params object[] args);
    T Resolve<T>(string key, string name, Func<object[], object> strategy) => Resolve<T>(key, [name, strategy]);
}
