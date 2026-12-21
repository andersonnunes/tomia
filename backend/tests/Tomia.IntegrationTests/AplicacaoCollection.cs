namespace Tomia.IntegrationTests;

// Todas as classes de integração dividem um único contêiner PostgreSQL. Ficam na mesma coleção
// para rodar em sequência, o que evita disputa pela variável DATABASE_CONNECTION_STRING.
[CollectionDefinition("Aplicacao")]
public sealed class AplicacaoCollection : ICollectionFixture<PostgresFixture>;
