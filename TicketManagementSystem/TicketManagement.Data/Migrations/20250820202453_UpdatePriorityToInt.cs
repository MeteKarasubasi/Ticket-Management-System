using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketManagement.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePriorityToInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Önce Priority üzerindeki index'i drop et
            migrationBuilder.DropIndex(
                name: "IX_Requests_Priority",
                table: "Requests");

            // Geçici bir column ekle
            migrationBuilder.AddColumn<int>(
                name: "PriorityTemp",
                table: "Requests",
                type: "int",
                nullable: false,
                defaultValue: 2);

            // Mevcut string değerleri int'e çevir
            migrationBuilder.Sql(@"
                UPDATE Requests 
                SET PriorityTemp = CASE 
                    WHEN Priority = 'Dusuk' OR Priority = 'Düşük' OR Priority = '1' THEN 1
                    WHEN Priority = 'Normal' OR Priority = '2' THEN 2
                    WHEN Priority = 'Yuksek' OR Priority = 'Yüksek' OR Priority = '3' THEN 3
                    WHEN Priority = 'Acil' OR Priority = 'Kritik' OR Priority = '4' THEN 4
                    ELSE 2
                END
            ");

            // Eski column'u sil
            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Requests");

            // Yeni column'u rename et
            migrationBuilder.RenameColumn(
                name: "PriorityTemp",
                table: "Requests",
                newName: "Priority");

            // Index'i yeniden oluştur
            migrationBuilder.CreateIndex(
                name: "IX_Requests_Priority",
                table: "Requests",
                column: "Priority");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Priority üzerindeki index'i drop et
            migrationBuilder.DropIndex(
                name: "IX_Requests_Priority",
                table: "Requests");

            // Geçici string column ekle
            migrationBuilder.AddColumn<string>(
                name: "PriorityTemp",
                table: "Requests",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "2");

            // Int değerleri string'e çevir
            migrationBuilder.Sql(@"
                UPDATE Requests 
                SET PriorityTemp = CASE 
                    WHEN Priority = 1 THEN 'Düşük'
                    WHEN Priority = 2 THEN 'Normal'
                    WHEN Priority = 3 THEN 'Yüksek'
                    WHEN Priority = 4 THEN 'Acil'
                    ELSE 'Normal'
                END
            ");

            // Eski column'u sil
            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Requests");

            // Yeni column'u rename et
            migrationBuilder.RenameColumn(
                name: "PriorityTemp",
                table: "Requests",
                newName: "Priority");

            // String Priority için index'i yeniden oluştur
            migrationBuilder.CreateIndex(
                name: "IX_Requests_Priority",
                table: "Requests",
                column: "Priority");
        }
    }
}
