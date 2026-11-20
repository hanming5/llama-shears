using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LlamaShears.Api.Tools.ModelContextProtocol.Dice;

public static class DiceServiceCollectionExtensions
{
    public static IServiceCollection AddDiceTools(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IRandom, SharedRandom>();
        services.TryAddSingleton<IDiceRoller, DiceRoller>();
        return services;
    }
}
