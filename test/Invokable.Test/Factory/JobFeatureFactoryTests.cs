namespace Invokable.Factory;

public class JobFeatureFactoryTests
{
    private sealed class TestFeature
    {
    }

    private sealed class TestFeatureFactory : JobFeatureFactory<TestFeature>
    {
        public override object CreateFeature(object? featureDescription) => new TestFeature();
    }

    [Test]
    public void FeatureType_returns_type_of_TFeature()
    {
        IJobFeatureFactory factory = new TestFeatureFactory();

        Assert.That(factory.FeatureType, Is.EqualTo(typeof(TestFeature)));
    }

    [Test]
    public void FeatureType_is_accessible_without_explicit_implementation()
    {
        var factory = new TestFeatureFactory();

        Assert.That(factory.FeatureType, Is.EqualTo(typeof(TestFeature)));
    }
}
