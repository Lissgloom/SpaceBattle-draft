namespace SpaceBattle.Lib.Negotiation.Infrastructure;

// Модуль регистрирует свои ключи в текущем Scope. Новый модуль = новый файл (OCP).
public interface IRulesModule
{
    void Register();
}


