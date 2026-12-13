using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ei_back.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterCatalogAndSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "attribution",
                table: "game_infos",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "game_infos",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source_reference",
                table: "game_infos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "character_suggestions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    language = table.Column<short>(type: "smallint", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    race = table.Column<int>(type: "integer", nullable: false),
                    strength = table.Column<int>(type: "integer", nullable: false),
                    dexterity = table.Column<int>(type: "integer", nullable: false),
                    intelligence = table.Column<int>(type: "integer", nullable: false),
                    constitution = table.Column<int>(type: "integer", nullable: false),
                    charisma = table.Column<int>(type: "integer", nullable: false),
                    wisdom = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_character_suggestions", x => x.id);
                    table.ForeignKey(
                        name: "FK_character_suggestions_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_character_suggestions_user_id_operation_id",
                table: "character_suggestions",
                columns: new[] { "user_id", "operation_id" },
                unique: true);

            migrationBuilder.Sql(
                """
                INSERT INTO game_infos (id, type, value, created_at, updated_at)
                SELECT seed.id, seed.type, seed.value, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
                FROM (VALUES
                    ('259b210e-fd8e-56e8-9db2-a1ba9b0e48e0'::uuid, 0, 'Alaric'),
                    ('87f188bc-be03-5e4a-90d0-2a20d9b4dc31'::uuid, 0, 'Baldric'),
                    ('0b9f211a-c5d9-5835-9a09-c852865be7aa'::uuid, 0, 'Caelum'),
                    ('a9402ae3-089f-578c-b2e9-27da4add07ce'::uuid, 0, 'Darian'),
                    ('bc18e723-2ef2-52ea-a590-4ffbf9687e8c'::uuid, 0, 'Edric'),
                    ('0736d667-58f4-5988-ba19-82bc7599749a'::uuid, 0, 'Faelar'),
                    ('869a9112-8323-59f6-96c4-0fd82f19d0f1'::uuid, 0, 'Gareth'),
                    ('a342018c-233c-5aae-a244-0414e1c67caa'::uuid, 0, 'Haldor'),
                    ('e7354760-271a-5230-b8e8-702085ef40ef'::uuid, 0, 'Iorlan'),
                    ('643d2087-0c08-55ae-87b2-8dded5b8a401'::uuid, 0, 'Jarek'),
                    ('95715d9a-02ef-5b42-8188-b1dba3871df3'::uuid, 0, 'Kael'),
                    ('216ff11f-073b-533c-bde6-4233e38e41dd'::uuid, 0, 'Leoric'),
                    ('174c5426-4789-5b73-b0ca-1aaac80cdcde'::uuid, 4, 'Takes the initiative when others hesitate'),
                    ('71d9af0c-1d58-58d3-a7f0-93f7e910a84c'::uuid, 4, 'Só confia em quem cumpre a palavra'),
                    ('35886530-0361-593d-b023-1dd1c14c6f4b'::uuid, 4, 'Observa antes de hablar'),
                    ('f5ce7f82-eea0-5f91-8ddf-efd1fea52ba7'::uuid, 4, 'Finds humor in tense moments'),
                    ('fdcdbef9-2c50-54f5-9b07-55c1d366568b'::uuid, 5, 'Cartógrafa'),
                    ('9edb7e95-f93d-5ea8-9d08-fe9fdfbf3673'::uuid, 5, 'Bookbinder'),
                    ('09587c15-ca46-5fa2-b11a-c55ac7551b9e'::uuid, 5, 'Herborista ambulante'),
                    ('47937c66-fa73-5326-90ea-53e13f668b7a'::uuid, 5, 'Barqueiro'),
                    ('9232eb8b-a4b9-5482-be21-2313bad4b3e6'::uuid, 6, 'Aprendeu o ofício numa caravana itinerante'),
                    ('2fe1d0d6-b0b0-5a9f-a863-ac92c4a3a991'::uuid, 6, 'Spent years maintaining a lighthouse'),
                    ('6935b153-4ca5-54e8-8242-9f17cece7848'::uuid, 6, 'Se crio entre los artesanos de un puerto'),
                    ('551f006d-3e08-5a2a-ac0a-2dbe26e5a474'::uuid, 6, 'Once guided travelers across isolated mountain passes'),
                    ('4e4423e4-00e0-5c2f-9386-13aa8c3ff612'::uuid, 7, 'Quer quitar uma dívida antiga'),
                    ('a1922111-275d-58aa-826d-2595b92039f9'::uuid, 7, 'Hopes to recover a lost family heirloom'),
                    ('67f35c60-0953-5705-afa6-c83216b7be99'::uuid, 7, 'Quiere encontrar a su hermana'),
                    ('4b177e0e-5b0a-52d4-999e-1d6dae5ba2d7'::uuid, 7, 'Wants to clear a mentor’s name'),
                    ('ef43519f-da85-5eab-85fa-50222188cc56'::uuid, 8, 'Falsificou um mapa importante'),
                    ('0d7a135a-8bf4-5d21-b2d1-7209efc48dfe'::uuid, 8, 'Owes a favor to a former rival'),
                    ('3e59a3d7-b01a-5d62-b4d5-ea19e562da2c'::uuid, 8, 'Oculta que perdió una carta importante'),
                    ('2f163e61-c58a-5b37-ba66-4adcc262b4ce'::uuid, 8, 'Made a promise that conflicts with a new friendship')
                ) AS seed(id, type, value)
                WHERE NOT EXISTS (
                    SELECT 1 FROM game_infos AS existing
                    WHERE existing.type = seed.type
                      AND lower(normalize(trim(existing.value))) = lower(normalize(seed.value))
                )
                ON CONFLICT DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM game_infos
                WHERE created_at = updated_at AND id IN (
                    '259b210e-fd8e-56e8-9db2-a1ba9b0e48e0',
                    '87f188bc-be03-5e4a-90d0-2a20d9b4dc31',
                    '0b9f211a-c5d9-5835-9a09-c852865be7aa',
                    'a9402ae3-089f-578c-b2e9-27da4add07ce',
                    'bc18e723-2ef2-52ea-a590-4ffbf9687e8c',
                    '0736d667-58f4-5988-ba19-82bc7599749a',
                    '869a9112-8323-59f6-96c4-0fd82f19d0f1',
                    'a342018c-233c-5aae-a244-0414e1c67caa',
                    'e7354760-271a-5230-b8e8-702085ef40ef',
                    '643d2087-0c08-55ae-87b2-8dded5b8a401',
                    '95715d9a-02ef-5b42-8188-b1dba3871df3',
                    '216ff11f-073b-533c-bde6-4233e38e41dd',
                    '174c5426-4789-5b73-b0ca-1aaac80cdcde',
                    '71d9af0c-1d58-58d3-a7f0-93f7e910a84c',
                    '35886530-0361-593d-b023-1dd1c14c6f4b',
                    'f5ce7f82-eea0-5f91-8ddf-efd1fea52ba7',
                    'fdcdbef9-2c50-54f5-9b07-55c1d366568b',
                    '9edb7e95-f93d-5ea8-9d08-fe9fdfbf3673',
                    '09587c15-ca46-5fa2-b11a-c55ac7551b9e',
                    '47937c66-fa73-5326-90ea-53e13f668b7a',
                    '9232eb8b-a4b9-5482-be21-2313bad4b3e6',
                    '2fe1d0d6-b0b0-5a9f-a863-ac92c4a3a991',
                    '6935b153-4ca5-54e8-8242-9f17cece7848',
                    '551f006d-3e08-5a2a-ac0a-2dbe26e5a474',
                    '4e4423e4-00e0-5c2f-9386-13aa8c3ff612',
                    'a1922111-275d-58aa-826d-2595b92039f9',
                    '67f35c60-0953-5705-afa6-c83216b7be99',
                    '4b177e0e-5b0a-52d4-999e-1d6dae5ba2d7',
                    'ef43519f-da85-5eab-85fa-50222188cc56',
                    '0d7a135a-8bf4-5d21-b2d1-7209efc48dfe',
                    '3e59a3d7-b01a-5d62-b4d5-ea19e562da2c',
                    '2f163e61-c58a-5b37-ba66-4adcc262b4ce'
                );
                """);

            migrationBuilder.DropTable(
                name: "character_suggestions");

            migrationBuilder.DropColumn(
                name: "attribution",
                table: "game_infos");

            migrationBuilder.DropColumn(
                name: "source",
                table: "game_infos");

            migrationBuilder.DropColumn(
                name: "source_reference",
                table: "game_infos");
        }
    }
}
