using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Minhapi.Migrations
{
    /// <inheritdoc />
    public partial class Atendimento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vendas",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    numero = table.Column<int>(type: "int", nullable: false),
                    data_operacional = table.Column<DateOnly>(type: "date", nullable: false),
                    ficha = table.Column<int>(type: "int", nullable: true),
                    cliente_id = table.Column<int>(type: "int", nullable: true),
                    usuario_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    total = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    forma_pagamento = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    valor_recebido = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    troco = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    aberta_em = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    apresentada_em = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    paga_em = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    paga_por_id = table.Column<int>(type: "int", nullable: true),
                    cancelada_em = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    cancelada_por_id = table.Column<int>(type: "int", nullable: true),
                    cancelamento_autorizado_por_id = table.Column<int>(type: "int", nullable: true),
                    motivo_cancelamento = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vendas", x => x.id);
                    table.ForeignKey(
                        name: "FK_vendas_clientes_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "clientes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vendas_usuarios_cancelada_por_id",
                        column: x => x.cancelada_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vendas_usuarios_cancelamento_autorizado_por_id",
                        column: x => x.cancelamento_autorizado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vendas_usuarios_paga_por_id",
                        column: x => x.paga_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vendas_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "estornos",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    venda_id = table.Column<int>(type: "int", nullable: false),
                    valor = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    motivo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    devolveu_estoque = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    solicitado_por_id = table.Column<int>(type: "int", nullable: false),
                    autorizado_por_id = table.Column<int>(type: "int", nullable: false),
                    criado_em = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_estornos", x => x.id);
                    table.ForeignKey(
                        name: "FK_estornos_usuarios_autorizado_por_id",
                        column: x => x.autorizado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_estornos_usuarios_solicitado_por_id",
                        column: x => x.solicitado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_estornos_vendas_venda_id",
                        column: x => x.venda_id,
                        principalTable: "vendas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "itens_venda",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    venda_id = table.Column<int>(type: "int", nullable: false),
                    produto_id = table.Column<int>(type: "int", nullable: false),
                    item_pai_id = table.Column<int>(type: "int", nullable: true),
                    categoria = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    nome_produto = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    preco_unitario = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    quantidade = table.Column<int>(type: "int", nullable: false),
                    proteinas = table.Column<int>(type: "int", nullable: true),
                    subtotal = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    lancado_em = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    lancado_por_id = table.Column<int>(type: "int", nullable: false),
                    removido = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    removido_em = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    removido_por_id = table.Column<int>(type: "int", nullable: true),
                    remocao_autorizada_por_id = table.Column<int>(type: "int", nullable: true),
                    motivo_remocao = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    removido_apos_receber = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_itens_venda", x => x.id);
                    table.ForeignKey(
                        name: "FK_itens_venda_itens_venda_item_pai_id",
                        column: x => x.item_pai_id,
                        principalTable: "itens_venda",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_venda_produtos_produto_id",
                        column: x => x.produto_id,
                        principalTable: "produtos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_venda_usuarios_lancado_por_id",
                        column: x => x.lancado_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_venda_usuarios_remocao_autorizada_por_id",
                        column: x => x.remocao_autorizada_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_venda_usuarios_removido_por_id",
                        column: x => x.removido_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_itens_venda_vendas_venda_id",
                        column: x => x.venda_id,
                        principalTable: "vendas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_estornos_autorizado_por_id",
                table: "estornos",
                column: "autorizado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_estornos_solicitado_por_id",
                table: "estornos",
                column: "solicitado_por_id");

            migrationBuilder.CreateIndex(
                name: "ux_estornos_venda",
                table: "estornos",
                column: "venda_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_itens_venda_item_pai_id",
                table: "itens_venda",
                column: "item_pai_id");

            migrationBuilder.CreateIndex(
                name: "IX_itens_venda_lancado_por_id",
                table: "itens_venda",
                column: "lancado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_itens_venda_produto_id",
                table: "itens_venda",
                column: "produto_id");

            migrationBuilder.CreateIndex(
                name: "IX_itens_venda_remocao_autorizada_por_id",
                table: "itens_venda",
                column: "remocao_autorizada_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_itens_venda_removido_por_id",
                table: "itens_venda",
                column: "removido_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_itens_venda_venda_id",
                table: "itens_venda",
                column: "venda_id");

            migrationBuilder.CreateIndex(
                name: "idx_vendas_ficha",
                table: "vendas",
                column: "ficha");

            migrationBuilder.CreateIndex(
                name: "idx_vendas_status",
                table: "vendas",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_vendas_cancelada_por_id",
                table: "vendas",
                column: "cancelada_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_vendas_cancelamento_autorizado_por_id",
                table: "vendas",
                column: "cancelamento_autorizado_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_vendas_cliente_id",
                table: "vendas",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "IX_vendas_paga_por_id",
                table: "vendas",
                column: "paga_por_id");

            migrationBuilder.CreateIndex(
                name: "IX_vendas_usuario_id",
                table: "vendas",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "ux_vendas_data_numero",
                table: "vendas",
                columns: new[] { "data_operacional", "numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "estornos");

            migrationBuilder.DropTable(
                name: "itens_venda");

            migrationBuilder.DropTable(
                name: "vendas");
        }
    }
}
