// Enforces the dependency rules of spec section 3 at the assembly level.
using System.Reflection;
using PosSaas.Api;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;

namespace PosSaas.UnitTests;

public class ArchitectureTests
{
    private static IEnumerable<Assembly> ModuleAssemblies() =>
        ModuleCatalog.All().Select(m => m.GetType().Assembly).Distinct();

    private static IEnumerable<Assembly> Kind(string prefix) =>
        ModuleAssemblies().Where(a => a.GetName().Name!.StartsWith(prefix));

    private static IEnumerable<Assembly> CoreAssemblies() =>
        ModuleAssemblies().Where(a => !a.GetName().Name!.StartsWith("PosSaas.Modules.") && !a.GetName().Name!.StartsWith("PosSaas.Integrations."));

    private static List<string> SolutionReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("PosSaas.")).ToList();

    [Fact]
    public void SharedKernel_references_no_solution_project()
    {
        Assert.Empty(SolutionReferences(typeof(IModule).Assembly));
    }

    [Fact]
    public void Infrastructure_references_only_the_shared_kernel()
    {
        Assert.All(SolutionReferences(typeof(AppDbContext).Assembly), name => Assert.Equal("PosSaas.SharedKernel", name));
    }

    [Fact]
    public void Core_never_references_modules_or_integrations()
    {
        Assert.NotEmpty(CoreAssemblies());
        Assert.All(CoreAssemblies(), assembly => Assert.DoesNotContain(
            SolutionReferences(assembly),
            name => name.StartsWith("PosSaas.Modules.") || name.StartsWith("PosSaas.Integrations.")));
    }

    [Fact]
    public void Modules_never_reference_other_modules_or_integrations()
    {
        Assert.All(Kind("PosSaas.Modules."), assembly => Assert.DoesNotContain(
            SolutionReferences(assembly),
            name => (name.StartsWith("PosSaas.Modules.") && name != assembly.GetName().Name) || name.StartsWith("PosSaas.Integrations.")));
    }

    [Fact]
    public void Integrations_never_reference_modules()
    {
        Assert.All(Kind("PosSaas.Integrations."), assembly =>
            Assert.DoesNotContain(SolutionReferences(assembly), name => name.StartsWith("PosSaas.Modules.")));
    }

    [Fact]
    public void Nothing_but_the_api_references_the_api()
    {
        Assert.All(ModuleAssemblies(), assembly => Assert.DoesNotContain("PosSaas.Api", SolutionReferences(assembly)));
    }

    [Theory]
    [InlineData("PosSaas.Modules.Supermarket")]
    [InlineData("PosSaas.Modules.Restaurant")]
    [InlineData("PosSaas.Modules.Gym")]
    [InlineData("PosSaas.Modules.Waiter")]
    [InlineData("PosSaas.Modules.VanSales")]
    [InlineData("PosSaas.Modules.Crm")]
    public void Coming_soon_stub_modules_have_no_entities(string assemblyName)
    {
        var assembly = Kind(assemblyName).Single();

        Assert.DoesNotContain(assembly.GetTypes(), t => typeof(Entity).IsAssignableFrom(t));
        Assert.Equal(["PosSaas.SharedKernel"], SolutionReferences(assembly));
    }
}
