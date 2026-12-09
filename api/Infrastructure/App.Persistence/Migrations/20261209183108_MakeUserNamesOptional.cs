using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209183108_MakeUserNamesOptional : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Users_GuestOrIdentity",
            table: "Users");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Users_GuestOrIdentity",
            table: "Users",
            sql: "(\"IsGuest\" AND \"Email\" IS NULL) OR (NOT \"IsGuest\" AND \"Email\" IS NOT NULL)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Users_GuestOrIdentity",
            table: "Users");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Users_GuestOrIdentity",
            table: "Users",
            sql: "(\"IsGuest\" AND \"Email\" IS NULL) OR (NOT \"IsGuest\" AND \"Email\" IS NOT NULL AND \"Name\" IS NOT NULL AND \"Surname\" IS NOT NULL)");
    }
}
