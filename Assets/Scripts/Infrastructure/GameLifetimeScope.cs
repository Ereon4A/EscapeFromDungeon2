using VContainer;
using VContainer.Unity;

namespace EscapeFromDungeon.Infrastructure
{
    /// <summary>
    /// Scope of the gameplay scene. Registers scene objects and per-floor services.
    /// </summary>
    public class GameLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
        }
    }
}
