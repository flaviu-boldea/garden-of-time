using Xunit.Abstractions;
using Xunit.Sdk;

namespace GardenOfTime.Tests.Specs;

/// <summary>Links a test to spec criteria, e.g. [Spec("GOT-001.1")]. Also emits a "Spec" trait for filtering.</summary>
[TraitDiscoverer("GardenOfTime.Tests.Specs.SpecTraitDiscoverer", "GardenOfTime.Tests")]
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class SpecAttribute(string id) : Attribute, ITraitAttribute
{
    public string Id { get; } = id;
}

public sealed class SpecTraitDiscoverer : ITraitDiscoverer
{
    public IEnumerable<KeyValuePair<string, string>> GetTraits(IAttributeInfo traitAttribute)
    {
        yield return new("Spec", (string)traitAttribute.GetConstructorArguments().First());
    }
}
