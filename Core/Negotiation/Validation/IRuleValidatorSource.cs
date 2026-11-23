using System.Collections.Generic;
using SpaceBattle.Lib.Negotiation.Schema;

namespace SpaceBattle.Lib.Negotiation.Validation;

// Источник проверок. Новая проверка = новый класс + (при необходимости) новый источник (OCP).
public interface IRuleValidatorSource
{
    IEnumerable<IRuleValidator> Create(IRuleCatalog catalog);
}


