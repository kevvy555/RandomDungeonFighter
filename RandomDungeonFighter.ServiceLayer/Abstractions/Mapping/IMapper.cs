namespace RandomDungeonFighter.ServiceLayer.Abstractions.Mapping;

public interface IMapper<in TSource, out TDestination>
{
    TDestination Map(TSource source);
}
