using System.Reflection;
using Autofac;
using FakeItEasy;
using Lamar;
using ZeUnit.Assertions;
using ZeUnit.Autofac;
using ZeUnit.FakeItEasy;
using ZeUnit.Lamar;

namespace ZeUnit.Tests;

public class DiComposerFallbackTests
{
    public interface IRegisteredService
    {
        string GetName();
    }

    public interface IUnregisteredMockDependency
    {
        string GetTag();
    }

    private sealed class RegisteredService : IRegisteredService
    {
        public string GetName() => "registered";
    }

    private sealed class SampleAutofacModule : global::Autofac.Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterType<RegisteredService>().As<IRegisteredService>();
        }
    }

    private sealed class SampleLamarRegistry : ServiceRegistry
    {
        public SampleLamarRegistry()
        {
            For<IRegisteredService>().Use<RegisteredService>();
        }
    }

    [AutofacContainer(typeof(SampleAutofacModule))]
    [Fakes]
    private sealed class AutofacContainerFirstTarget(
        IRegisteredService service,
        Fake<IUnregisteredMockDependency> fake)
    {
        public string Describe()
        {
            fake.CallsTo(x => x.GetTag()).Returns("mocked");
            return $"{service.GetName()}:{fake.FakedObject.GetTag()}";
        }
    }

    [LamarContainer(typeof(SampleLamarRegistry))]
    [Fakes]
    private sealed class LamarFirstTarget(
        IRegisteredService service,
        Fake<IUnregisteredMockDependency> fake)
    {
        public string Describe()
        {
            fake.CallsTo(x => x.GetTag()).Returns("lamar-mocked");
            return $"{service.GetName()}:{fake.FakedObject.GetTag()}";
        }
    }

    public Fact AutofacContainerAttributeAndFallbackToFakesWorksRegardlessOfOrder()
    {
        var typeInfo = typeof(AutofacContainerFirstTarget).GetTypeInfo();
        using var factory = new TransientLifecycleFactory(typeInfo, new ComposerClassFactory(typeInfo));

        var target = (AutofacContainerFirstTarget)factory.Get();
        return target.Describe().Is("registered:mocked");
    }

    public Fact LamarContainerFallsBackToSubsequentComposersViaTryGetInstance()
    {
        var typeInfo = typeof(LamarFirstTarget).GetTypeInfo();
        using var factory = new TransientLifecycleFactory(typeInfo, new ComposerClassFactory(typeInfo));

        var target = (LamarFirstTarget)factory.Get();
        return target.Describe().Is("registered:lamar-mocked");
    }
}
