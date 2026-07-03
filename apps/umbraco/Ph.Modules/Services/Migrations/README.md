# Migrations

A migration is a piece of code that is run when the application starts and is usually only run once. It is used when you want to update something from one state to another and, when completed, it will never run again. A classic exmple is creating or changing a database schema but they can be used for anything where you want to run code just the one time.

## Run Once

As mentioned, a migration runs automatically when Umbraco first starts and only runs if it hasn't run before. But how does Umbraco keep track of this? Well, each migration is given a unique identifier key and this is then added to the database when it completes. Umbraco will add a new entry into the `umbracoKeyValue` table like so:

| key                                                 | value            | updated                 |
|-----------------------------------------------------|------------------|-------------------------|
| Umbraco.Core.Upgrader.State+EditorNotesMigration    | ContentmentNotes | 2024-09-18 10:00:38.127 |
| Umbraco.Core.Upgrader.State+JobAlert                | jobalert-db      | 2022-12-06 16:44:38.850 |
| Umbraco.Core.Upgrader.State+JobAlertRun             | jobalertstats-db | 2024-08-02 11:27:17.100 |
| Umbraco.Core.Upgrader.State+OpenAITokenLog          | openailog-db     | 2023-01-30 12:26:37.607 |
| Umbraco.Core.Upgrader.State+PhCreativeUserMigration | HappyDanceUsers  | 2024-08-13 17:00:05.650 |

You can see, for example, that the migration called "EditorNotesMigration" ran on 2024-09-18.

If you wish to run a migration again that has already run then you will need to delete the equivalent row from this table. Currently there doesn't seem to be any way to do this apart from in SQL.

Be aware that migrations are environment specific (as UAT and Production have different databases). However, if the code is deployed to Production it should just run there.

## Services

Any services you call from a migration must be registered as a Singleton in the composer eg.

```csharp
public sealed class RegisterServices : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<EditorNotesMigrationService>();
    }
}
```

## Examples

In our codebase we have a few migrations for DB stuff, but in this Migrations folder there are two examples:

### Editor Notes Migration

This migrates the `tooorangey.EditorNotes` datatype (which is not compatabile with v13) to the equivalent Contentment datatype called `Umbraco.Community.Contentment.Notes`.

### User Migration Service

This updates users and migrates them from a `ph-creative.com` email to a `happydance.love` email.

See https://happydance.atlassian.net/wiki/spaces/HappyDance/pages/100171923/Migrating+Ph+to+HappyDance

### HMAC Migration Service

This migration updates images in rich-text editor blocks to have an HMAC hash appended to the URL for security purposes. It only runs if HMAC imaging is configured in config. 

You can test this on a specific node by injecting `BlockListHmacMigrator` and calling `ProcessNode(int contentId, bool dryRun = true)` which will process the node and return a report of what would be changed. If you set `dryRun` to false then it will actually make the changes.

## Useful Links

https://docs.umbraco.com/umbraco-cms/v/13.latest-lts/extending/database#schema-class-and-migrations

https://cornehoskam.com/posts/how-to-create-run-migrations-umbraco-v10

