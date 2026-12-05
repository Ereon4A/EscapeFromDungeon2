using EscapeFromDungeon.Run;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace EscapeFromDungeon.Infrastructure
{
    /// <summary>
    /// Scope of the gameplay scene. Registers scene objects and per-floor services.
    /// Objects spawned at runtime are injected via IObjectResolver.Instantiate.
    /// </summary>
    public class GameLifetimeScope : LifetimeScope
    {
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private CaveGenerator _caveGenerator;
        [SerializeField] private PlayerInventory _playerInventory;
        [SerializeField] private EnemyAgent[] _sceneEnemies;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_gameManager).As<IGameFlow>().AsSelf();
            builder.RegisterComponent(_caveGenerator);
            builder.RegisterComponent(_playerInventory);

            builder.RegisterBuildCallback(container =>
            {
                foreach (EnemyAgent enemy in _sceneEnemies)
                {
                    if (enemy != null) container.Inject(enemy);
                }
            });
        }
    }
}
