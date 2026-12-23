using EscapeFromDungeon.Networking;
using EscapeFromDungeon.Run;
using EscapeFromDungeon.Saving;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace EscapeFromDungeon.Infrastructure
{
    /// <summary>
    /// Root scope that lives for the whole application (spawned by VContainerSettings).
    /// Holds services that must survive scene loads, e.g. run state and saving.
    /// Scene scopes become its children automatically.
    /// </summary>
    public class ProjectLifetimeScope : LifetimeScope
    {
        [Tooltip("Everything that can be spawned over the network. Netcode keeps this list up to date by itself.")]
        [SerializeField] private NetworkPrefabsList _networkPrefabs;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<RunState>(Lifetime.Singleton);
            builder.Register<IRunSeedProvider, RandomRunSeedProvider>(Lifetime.Singleton);
            builder.Register<ISaveService, PlayerPrefsSaveService>(Lifetime.Singleton);

            builder.Register(_ => NetworkManagerFactory.Create(_networkPrefabs), Lifetime.Singleton);
            builder.RegisterEntryPoint<NetworkSession>().AsSelf();
        }
    }
}
