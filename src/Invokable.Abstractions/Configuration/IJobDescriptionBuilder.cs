namespace Invokable.Configuration;

public interface IJobDescriptionBuilder
{
    IJobDescriptionBuilder Id(string Id);

    IJobDescriptionBuilder AsSingleton();

    IJobDescriptionBuilder AsScoped();
}