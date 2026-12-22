using System.Linq.Expressions;

using Invokable.Configuration;
namespace Invokable.Abstractions.Test.Configuration;

public class JobDescriptionCollectionTests
{
    [Test]
    public void Add_registers_description_returns_builder_and_mutations_apply()
    {
        var collection = new JobDescriptionCollection();
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);

        var result = collection.Add(description);

        Assert.That(result, Is.AssignableTo<IJobDescriptionBuilder>());

        result.Id("renamed").AsScoped();

        Assert.That(description.Id, Is.EqualTo("renamed"));
        Assert.That(description.TargetObjectLifetime, Is.EqualTo(TargetObjectLifetime.Scoped));
        Assert.That(collection.Read("renamed"), Is.SameAs(description));
        Assert.That(collection.ReadAll(), Is.EquivalentTo(new[] { description }));
    }

    [Test]
    public void Add_throws_invalid_operation_exception_for_duplicate_id()
    {
        var collection = new JobDescriptionCollection();
        collection.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        var exception = Assert.Throws<InvalidOperationException>(() =>
            collection.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!)));

        Assert.That(exception!.Message, Does.Contain("job-1"));
    }

    [Test]
    public void Add_delegate_overload_uses_target_and_method()
    {
        var collection = new JobDescriptionCollection();
        var target = new TestTarget();

        collection.Add(target.Run).Id("job-1");

        var description = collection.Read("job-1");
        Assert.That(description.TargetObject, Is.SameAs(target));
        Assert.That(description.TargetMethod, Is.EqualTo(typeof(TestTarget).GetMethod(nameof(TestTarget.Run))));
    }

    [Test]
    public void Add_expression_overload_resolves_target_method()
    {
        var collection = new JobDescriptionCollection();
        Expression<Func<TestTarget, Delegate>> targetExpression = static target => target.Run;

        collection.Add(targetExpression).Id("job-1");

        var description = collection.Read("job-1");
        Assert.That(description.TargetObject, Is.Null);
        Assert.That(description.TargetMethod, Is.EqualTo(typeof(TestTarget).GetMethod(nameof(TestTarget.Run))));
    }

    [Test]
    public void Read_throws_job_not_found_exception_for_unknown_id()
    {
        var collection = new JobDescriptionCollection();

        var exception = Assert.Throws<JobNotFoundException>(() => collection.Read("unknown"));

        Assert.That(exception!.JobId, Is.EqualTo("unknown"));
    }

    [Test]
    public void Read_throws_argument_exception_for_invalid_id()
    {
        var collection = new JobDescriptionCollection();

        Assert.Throws<ArgumentNullException>(() => collection.Read(null!));
        Assert.Throws<ArgumentException>(() => collection.Read("  "));
    }

    [Test]
    public void Find_returns_null_for_unknown_id()
    {
        var collection = new JobDescriptionCollection();

        Assert.That(collection.Find("unknown"), Is.Null);
    }

    [Test]
    public void ReadAll_returns_empty_collection_when_nothing_is_registered()
    {
        var collection = new JobDescriptionCollection();

        Assert.That(collection.ReadAll(), Is.Empty);
    }

    [Test]
    public void Remove_removes_registered_description()
    {
        var collection = new JobDescriptionCollection();
        collection.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        var removed = collection.Remove("job-1");

        Assert.That(removed, Is.True);
        Assert.That(collection.Find("job-1"), Is.Null);
    }

    [Test]
    public void Remove_returns_false_for_unknown_id()
    {
        var collection = new JobDescriptionCollection();

        Assert.That(collection.Remove("unknown"), Is.False);
    }

    private sealed class TestTarget
    {
        public void Run()
        {
        }
    }
}
