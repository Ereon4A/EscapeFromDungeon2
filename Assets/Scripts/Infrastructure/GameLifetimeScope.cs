using EscapeFromDungeon.Controls;
using EscapeFromDungeon.Networking;
using EscapeFromDungeon.Players;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.World;
using UnityEngine;
using UnityEngine.InputSystem;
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
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private LevelBuilder _levelBuilder;
        [SerializeField] private PlayerHud _playerHud;
        [SerializeField] private PlayerAvatar _playerPrefab;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<PlayerInputReader>(Lifetime.Singleton).WithParameter(_inputActions);

            builder.RegisterComponent(_gameManager).As<IGameFlow>().AsSelf();
            builder.RegisterComponent(_levelBuilder);
            builder.RegisterComponent(_playerHud);
            builder.Register<PlayerRegistry>(Lifetime.Singleton);
            builder.Register<ChestDirector>(Lifetime.Singleton);
            builder.RegisterEntryPoint<RunEndSync>().AsSelf();

            // Start in this order: a session first, then whoever waits for the floor, then the floor
            builder.RegisterEntryPoint<SoloHostStarter>();
            builder.RegisterEntryPoint<PlayerSpawner>().WithParameter(_playerPrefab);
            builder.RegisterEntryPoint<FloorSync>().AsSelf();

            // Ticked every frame by VContainer; shifts the maze once the level is built
            builder.RegisterEntryPoint<MazeShiftDirector>().AsSelf();
        }
    }
}
