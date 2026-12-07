// Guards module registration: unique kebab-case keys, and every catalogue app has a backend module.
using System.Text.RegularExpressions;
using PosSaas.Api;
using PosSaas.ModuleRegistry.Domain;

namespace PosSaas.UnitTests;

public partial class ModuleCatalogTests
{
    [Fact]
    public void Module_keys_are_unique_and_kebab_case()
    {
        var keys = ModuleCatalog.All().Select(m => m.Key).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.All(keys, key => Assert.Matches(KebabCase(), key));
    }

    [Fact]
    public void Every_catalogue_application_has_a_registered_module()
    {
        var registered = ModuleCatalog.All().Select(m => m.Key).ToHashSet();

        Assert.All(ModuleCatalogue.All, d => Assert.Contains(d.Key, registered));
    }

    [Fact]
    public void Catalogue_dependencies_point_to_catalogue_modules()
    {
        var keys = ModuleCatalogue.All.Select(d => d.Key).ToHashSet();

        Assert.All(ModuleCatalogue.All.SelectMany(d => d.RequiresKeys), required => Assert.Contains(required, keys));
    }

    [GeneratedRegex("^[a-z]+(-[a-z]+)*$")]
    private static partial Regex KebabCase();
}
