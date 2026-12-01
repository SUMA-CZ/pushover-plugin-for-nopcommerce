using FluentMigrator;
using FluentMigrator.Builders.Create.Table;
using Nop.Data.Extensions;
using Nop.Data.Mapping.Builders;
using Nop.Data.Migrations;
using Nop.Plugin.Misc.Pushover.Domain;

namespace Nop.Plugin.Misc.Pushover.Data;

[NopMigration("2026-12-01 12:00:00", "Misc.Pushover base schema", MigrationProcessType.Installation)]
public class SchemaMigration : Migration
{
    public override void Up()
    {
        this.CreateTableIfNotExists<PushoverMessage>();
    }

    public override void Down()
    {
        this.DeleteTableIfExists<PushoverMessage>();
    }
}

public class PushoverMessageBuilder : NopEntityBuilder<PushoverMessage>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(PushoverMessage.Title)).AsString(PushoverDefaults.TitleMaxLength).NotNullable()
            .WithColumn(nameof(PushoverMessage.Text)).AsString(PushoverDefaults.TextMaxLength).NotNullable()
            .WithColumn(nameof(PushoverMessage.Url)).AsString(PushoverDefaults.UrlMaxLength).Nullable()
            .WithColumn(nameof(PushoverMessage.Sound)).AsString(100).Nullable()
            .WithColumn(nameof(PushoverMessage.Error)).AsString(1000).Nullable()
            .WithColumn(nameof(PushoverMessage.StatusId)).AsInt32().NotNullable().Indexed()
            .WithColumn(nameof(PushoverMessage.CreatedOnUtc)).AsDateTime2().NotNullable().Indexed();
    }
}
