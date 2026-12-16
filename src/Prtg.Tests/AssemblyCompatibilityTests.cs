using Clc.Prtg;
using System.Reflection;
#if NET10_0_OR_GREATER
using System.Runtime.Loader;
#endif
using Xunit;

public class AssemblyCompatibilityTests
{
    [Fact]
    public void ResolvesAssemblyReferenceFromExistingConsumers()
    {
        var reference = new AssemblyName("prtg-helper, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null");
        var library = typeof(SensorResult).Assembly;
#if NET10_0_OR_GREATER
        // A test host can resolve a mismatched version from its own dependencies.
        var context = new AssemblyLoadContext("legacy-consumer", isCollectible: true);
        try
        {
            var deployed = context.LoadFromAssemblyPath(library.Location);
            Assert.Same(deployed, context.LoadFromAssemblyName(reference));
        }
        finally
        {
            context.Unload();
        }
#endif
        Assert.Equal(reference.FullName, library.FullName);
    }
}
