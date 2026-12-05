using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Minhapi.Migrations
{
    /// <inheritdoc />
    public partial class OperacaoCaixaEstoque : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "caixa_id",
                table: "vendas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "caixa_id",
                table: "estornos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "limite_sangria",
                table: "configuracoes",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 200m); // regra 26: a linha de configuração que já existe ganha o limite padrão

            migrationBuilder.AddColumn<bool>(
                name: "suprimento_exige_senha",
                table: "configuracoes",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true); // regra 27: suprimento exige o Administrador por padrão

            migrationBuilder.CreateTable(
                name: "caixas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    data_operacional = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    saldo_inicial = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    aberto_por_id = table.Column<int>(type: "int", nullable: false),
                    aberto_em = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    fechado_por_id = table.Column<int>(type: "int", nullable: true),
                    fechado_em = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    valor_contado = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    valor_esperado = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    diferenca = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    unico_aberto = table.Column<int>(type: "int", nullable: true, computedColumnSql: "(CASE WHEN status = 'Aberto' THEN 1 ELSE NULL END)", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_caixas", x => x.id);
                    table.ForeignKey(
                        name: "FK_caixas_usuarios_aberto_por_id",
                        column: x => x.aberto_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_caixas_usuarios_fechado_por_id",
                        column: x => x.fechado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "movimentacoes_estoque",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    produto_id = table.Column<int>(type: "int", nullable: false),
                    tipo = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    quantidade = table.Column<int>(type: "int", nullable: false),
                    estoque_depois = table.Column<int>(type: "int", nullable: false),
                    motivo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    usuario_id = table.Column<int>(type: "int", nullable: false),
                    venda_id = table.Column<int>(type: "int", nullable: true),
                    criado_em = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movimentacoes_estoque", x => x.id);
                    table.ForeignKey(
                        name: "FK_movimentacoes_estoque_produtos_produto_id",
                        column: x => x.produto_id,
                        principalTable: "produtos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimentacoes_estoque_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimentacoes_estoque_vendas_venda_id",
                        column: x => x.venda_id,
                        principalTable: "vendas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "movimentos_caixa",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    caixa_id = table.Column<int>(type: "int", nullable: false),
                    tipo = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    valor = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    motivo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    usuario_id = table.Column<int>(type: "int", nullable: false),
                    autorizado_por_id = table.Column<int>(type: "int", nullable: true),
                    criado_em = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movimentos_caixa", x => x.id);
                    table.ForeignKey(
                        name: "FK_movimentos_caixa_caixas_caixa_id",
                        column: x => x.caixa_id,
                        principalTable: "caixas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimentos_caixa_usuarios_autorizado_por_id",
                        column: x => x.autorizado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimentos_caixa_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_vendas_caixa_id",
                table: "vendas",
                column: "caixa_id");

            migrationBuilder.CreateIndex(
                name: "IX_estornos_caixa_id",
                table: "estornos",
                column: "caixa_id");

            migrationBuilder.CreateIndex(
                name: "idx_caixas_data",
                table: "caixas",
                column: "data_operacional");

            migrationBuilder.CreateIndex(
                name: "IX_caixas_aberto_por_id",
                table: "caixas",
                column: "aberto_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_caixas_fechado_por_id",
                table: "caixas",
                column: "fechado_por_id");

            migrationBuilder.CreateIndex(
                name: "ux_caixas_um_aberto",
                table: "caixas",
                column: "unico_aberto",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "idx_mov_estoque_produto",
                table: "movimentacoes_estoque",
                columns: new[] { "produto_id", "criado_em" });

            migrationBuilder.CreateIndex(
                name: "IX_movimentacoes_estoque_usuario_id",
                table: "movimentacoes_estoque",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimentacoes_estoque_venda_id",
                table: "movimentacoes_estoque",
                column: "venda_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimentos_caixa_autorizado_por_id",
                table: "movimentos_caixa",
                column: "autorizado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimentos_caixa_caixa_id",
                table: "movimentos_caixa",
                column: "caixa_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimentos_caixa_usuario_id",
                table: "movimentos_caixa",
                column: "usuario_id");

            migrationBuilder.AddForeignKey(
                name: "FK_estornos_caixas_caixa_id",
                table: "estornos",
                column: "caixa_id",
                principalTable: "caixas",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_vendas_caixas_caixa_id",
                table: "vendas",
                column: "caixa_id",
                principalTable: "caixas",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_estornos_caixas_caixa_id",
                table: "estornos");

            migrationBuilder.DropForeignKey(
                name: "FK_vendas_caixas_caixa_id",
                table: "vendas");

            migrationBuilder.DropTable(
                name: "movimentacoes_estoque");

            migrationBuilder.DropTable(
                name: "movimentos_caixa");

            migrationBuilder.DropTable(
                name: "caixas");

            migrationBuilder.DropIndex(
                name: "IX_vendas_caixa_id",
                table: "vendas");

            migrationBuilder.DropIndex(
                name: "IX_estornos_caixa_id",
                table: "estornos");

            migrationBuilder.DropColumn(
                name: "caixa_id",
                table: "vendas");

            migrationBuilder.DropColumn(
                name: "caixa_id",
                table: "estornos");

            migrationBuilder.DropColumn(
                name: "limite_sangria",
                table: "configuracoes");

            migrationBuilder.DropColumn(
                name: "suprimento_exige_senha",
                table: "configuracoes");
        }
    }
}
