using NUnit.Framework;
using VContainer;

namespace EscapeFromDungeon.Tests
{
    /// <summary>
    /// Verifies that VContainer is referenced and a container can be built outside a scene.
    /// </summary>
    public class ContainerSmokeTests
    {
        private interface IGreeter
        {
            string Greet();
        }

        private class Greeter : IGreeter
        {
            public string Greet() => "hello";
        }

        private class GreeterUser
        {
            public IGreeter Greeter { get; }

            public GreeterUser(IGreeter greeter)
            {
                Greeter = greeter;
            }
        }

        [Test]
        public void Resolve_ConstructorDependency_IsInjected()
        {
            var builder = new ContainerBuilder();
            builder.Register<IGreeter, Greeter>(Lifetime.Singleton);
            builder.Register<GreeterUser>(Lifetime.Transient);

            using var container = builder.Build();
            var user = container.Resolve<GreeterUser>();

            Assert.That(user.Greeter.Greet(), Is.EqualTo("hello"));
        }

        [Test]
        public void Resolve_Singleton_ReturnsSameInstance()
        {
            var builder = new ContainerBuilder();
            builder.Register<IGreeter, Greeter>(Lifetime.Singleton);

            using var container = builder.Build();

            Assert.That(container.Resolve<IGreeter>(), Is.SameAs(container.Resolve<IGreeter>()));
        }
    }
}
