using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssistenteInstagram.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInstagramChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActionExecutions_ActionRequests_ActionRequestId1",
                table: "ActionExecutions");

            migrationBuilder.DropIndex(
                name: "IX_ActionExecutions_ActionRequestId1",
                table: "ActionExecutions");

            migrationBuilder.DropColumn(
                name: "ActionRequestId1",
                table: "ActionExecutions");

            migrationBuilder.CreateTable(
                name: "InstagramConversations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstagramAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExternalUserId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LastMessagePreview = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastMessageAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UnreadCount = table.Column<int>(type: "int", nullable: false),
                    IsArchived = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstagramConversations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstagramConversations_InstagramAccounts_InstagramAccountId",
                        column: x => x.InstagramAccountId,
                        principalTable: "InstagramAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstagramDirectMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstagramConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Direction = table.Column<int>(type: "int", nullable: false),
                    ExternalMessageId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    RawPayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstagramDirectMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstagramDirectMessages_InstagramConversations_InstagramConversationId",
                        column: x => x.InstagramConversationId,
                        principalTable: "InstagramConversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstagramConversations_InstagramAccountId_ExternalUserId",
                table: "InstagramConversations",
                columns: new[] { "InstagramAccountId", "ExternalUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstagramDirectMessages_InstagramConversationId",
                table: "InstagramDirectMessages",
                column: "InstagramConversationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstagramDirectMessages");

            migrationBuilder.DropTable(
                name: "InstagramConversations");

            migrationBuilder.AddColumn<Guid>(
                name: "ActionRequestId1",
                table: "ActionExecutions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActionExecutions_ActionRequestId1",
                table: "ActionExecutions",
                column: "ActionRequestId1");

            migrationBuilder.AddForeignKey(
                name: "FK_ActionExecutions_ActionRequests_ActionRequestId1",
                table: "ActionExecutions",
                column: "ActionRequestId1",
                principalTable: "ActionRequests",
                principalColumn: "Id");
        }
    }
}
