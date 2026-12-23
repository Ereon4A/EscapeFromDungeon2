using VContainer.Unity;

namespace EscapeFromDungeon.Networking
{
    /// <summary>
    /// Hosts a session when the gameplay scene is played directly in the editor, without going through the menu.
    /// </summary>
    public sealed class SoloHostStarter : IStartable
    {
        private readonly NetworkSession _session;

        public SoloHostStarter(NetworkSession session)
        {
            _session = session;
        }

        public void Start()
        {
            if (!_session.IsActive) _session.StartHost();
        }
    }
}
