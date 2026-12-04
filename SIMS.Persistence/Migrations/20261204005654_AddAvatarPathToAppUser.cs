using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIMS.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAvatarPathToAppUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('AspNetUsers', 'AvatarPath') IS NULL
    ALTER TABLE AspNetUsers ADD AvatarPath NVARCHAR(MAX) NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('AspNetUsers', 'AvatarPath') IS NOT NULL
    ALTER TABLE AspNetUsers DROP COLUMN AvatarPath;");
        }
    }
}