namespace Supermarket.IntegrationTests.Fixtures;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresDockerFixture>
{
    public const string Name = "postgres-integration";
}
