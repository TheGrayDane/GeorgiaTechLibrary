namespace NotificationService.Tests;

[CollectionDefinition("NotificationDatabase")]
public sealed class NotificationDatabaseCollection
    : ICollectionFixture<NotificationDatabaseFixture>
{
    public const string Name = "NotificationDatabase";
}