using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace EscapeFromDungeon.Infrastructure
{
    /// <summary>
    /// Scope of the main menu scene.
    /// </summary>
    public class MainMenuLifetimeScope : LifetimeScope
    {
        [SerializeField] private MainMenu _mainMenu;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_mainMenu);
        }
    }
}
