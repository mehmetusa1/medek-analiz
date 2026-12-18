using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Medek.Api.Migrations
{
    /// <inheritdoc />
    public partial class Baslangic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AdSoyad = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Eposta = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Rol = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ParolaOzeti = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Programlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProgramAdi = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    BolumAdi = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Kod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Programlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Dersler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProgramId = table.Column<int>(type: "integer", nullable: false),
                    OgretimElemaniId = table.Column<int>(type: "integer", nullable: true),
                    Kod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Ad = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    AkademikYil = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Donem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Kredi = table.Column<int>(type: "integer", nullable: false),
                    Akts = table.Column<int>(type: "integer", nullable: false),
                    EsikCokIyi = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    EsikYeterli = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    EsikGelistirilmeli = table.Column<decimal>(type: "numeric(5,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dersler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dersler_Kullanicilar_OgretimElemaniId",
                        column: x => x.OgretimElemaniId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Dersler_Programlar_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramCiktilari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProgramId = table.Column<int>(type: "integer", nullable: false),
                    Kod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramCiktilari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgramCiktilari_Programlar_ProgramId",
                        column: x => x.ProgramId,
                        principalTable: "Programlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DersOgrenmeCiktilari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DersId = table.Column<int>(type: "integer", nullable: false),
                    Kod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                    IliskiliKonu = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HedefKazanimYuzdesi = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersOgrenmeCiktilari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DersOgrenmeCiktilari_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Ogrenciler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DersId = table.Column<int>(type: "integer", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ogrenciler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ogrenciler_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Sinavlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DersId = table.Column<int>(type: "integer", nullable: false),
                    Ad = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Tur = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    AkademikYil = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Donem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ToplamPuan = table.Column<decimal>(type: "numeric(6,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sinavlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sinavlar_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CiktiIliskileri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocId = table.Column<int>(type: "integer", nullable: false),
                    PcId = table.Column<int>(type: "integer", nullable: false),
                    IliskiAgirligi = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CiktiIliskileri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CiktiIliskileri_DersOgrenmeCiktilari_DocId",
                        column: x => x.DocId,
                        principalTable: "DersOgrenmeCiktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CiktiIliskileri_ProgramCiktilari_PcId",
                        column: x => x.PcId,
                        principalTable: "ProgramCiktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IyilestirmeFaaliyetleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DersId = table.Column<int>(type: "integer", nullable: false),
                    DocId = table.Column<int>(type: "integer", nullable: false),
                    IliskiliKonu = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FaaliyetAciklamasi = table.Column<string>(type: "character varying(800)", maxLength: 800, nullable: false),
                    OneriKaynagi = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SorumluKisi = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    HedefTarih = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Durum = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OncekiKazanimYuzdesi = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    SonrakiKazanimYuzdesi = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    IzlemeNotu = table.Column<string>(type: "character varying(800)", maxLength: 800, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IyilestirmeFaaliyetleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IyilestirmeFaaliyetleri_DersOgrenmeCiktilari_DocId",
                        column: x => x.DocId,
                        principalTable: "DersOgrenmeCiktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IyilestirmeFaaliyetleri_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnalizSonuclari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DersId = table.Column<int>(type: "integer", nullable: false),
                    SinavId = table.Column<int>(type: "integer", nullable: true),
                    AnalizDonemi = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    HesaplamaSurumu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RaporJson = table.Column<string>(type: "text", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalizSonuclari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnalizSonuclari_Dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "Dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AnalizSonuclari_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sorular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SinavId = table.Column<int>(type: "integer", nullable: false),
                    SoruNo = table.Column<int>(type: "integer", nullable: false),
                    Baslik = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MaksimumPuan = table.Column<decimal>(type: "numeric(6,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sorular", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sorular_Sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "Sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OgrenciCevaplari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OgrenciId = table.Column<int>(type: "integer", nullable: false),
                    SoruId = table.Column<int>(type: "integer", nullable: false),
                    AlinanPuan = table.Column<decimal>(type: "numeric(6,2)", nullable: true),
                    DegerlendirmeDurumu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OgrenciCevaplari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OgrenciCevaplari_Ogrenciler_OgrenciId",
                        column: x => x.OgrenciId,
                        principalTable: "Ogrenciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OgrenciCevaplari_Sorular_SoruId",
                        column: x => x.SoruId,
                        principalTable: "Sorular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SoruCiktiIliskileri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SoruId = table.Column<int>(type: "integer", nullable: false),
                    DocId = table.Column<int>(type: "integer", nullable: false),
                    KatkiYuzdesi = table.Column<decimal>(type: "numeric(5,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SoruCiktiIliskileri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SoruCiktiIliskileri_DersOgrenmeCiktilari_DocId",
                        column: x => x.DocId,
                        principalTable: "DersOgrenmeCiktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SoruCiktiIliskileri_Sorular_SoruId",
                        column: x => x.SoruId,
                        principalTable: "Sorular",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnalizSonuclari_DersId",
                table: "AnalizSonuclari",
                column: "DersId");

            migrationBuilder.CreateIndex(
                name: "IX_AnalizSonuclari_SinavId",
                table: "AnalizSonuclari",
                column: "SinavId");

            migrationBuilder.CreateIndex(
                name: "IX_CiktiIliskileri_DocId_PcId",
                table: "CiktiIliskileri",
                columns: new[] { "DocId", "PcId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CiktiIliskileri_PcId",
                table: "CiktiIliskileri",
                column: "PcId");

            migrationBuilder.CreateIndex(
                name: "IX_Dersler_OgretimElemaniId",
                table: "Dersler",
                column: "OgretimElemaniId");

            migrationBuilder.CreateIndex(
                name: "IX_Dersler_ProgramId",
                table: "Dersler",
                column: "ProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_DersOgrenmeCiktilari_DersId_Kod",
                table: "DersOgrenmeCiktilari",
                columns: new[] { "DersId", "Kod" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IyilestirmeFaaliyetleri_DersId",
                table: "IyilestirmeFaaliyetleri",
                column: "DersId");

            migrationBuilder.CreateIndex(
                name: "IX_IyilestirmeFaaliyetleri_DocId",
                table: "IyilestirmeFaaliyetleri",
                column: "DocId");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Eposta",
                table: "Kullanicilar",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OgrenciCevaplari_OgrenciId_SoruId",
                table: "OgrenciCevaplari",
                columns: new[] { "OgrenciId", "SoruId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OgrenciCevaplari_SoruId",
                table: "OgrenciCevaplari",
                column: "SoruId");

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_DersId_OgrenciNo",
                table: "Ogrenciler",
                columns: new[] { "DersId", "OgrenciNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramCiktilari_ProgramId_Kod",
                table: "ProgramCiktilari",
                columns: new[] { "ProgramId", "Kod" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sinavlar_DersId",
                table: "Sinavlar",
                column: "DersId");

            migrationBuilder.CreateIndex(
                name: "IX_SoruCiktiIliskileri_DocId",
                table: "SoruCiktiIliskileri",
                column: "DocId");

            migrationBuilder.CreateIndex(
                name: "IX_SoruCiktiIliskileri_SoruId_DocId",
                table: "SoruCiktiIliskileri",
                columns: new[] { "SoruId", "DocId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sorular_SinavId_SoruNo",
                table: "Sorular",
                columns: new[] { "SinavId", "SoruNo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalizSonuclari");

            migrationBuilder.DropTable(
                name: "CiktiIliskileri");

            migrationBuilder.DropTable(
                name: "IyilestirmeFaaliyetleri");

            migrationBuilder.DropTable(
                name: "OgrenciCevaplari");

            migrationBuilder.DropTable(
                name: "SoruCiktiIliskileri");

            migrationBuilder.DropTable(
                name: "ProgramCiktilari");

            migrationBuilder.DropTable(
                name: "Ogrenciler");

            migrationBuilder.DropTable(
                name: "DersOgrenmeCiktilari");

            migrationBuilder.DropTable(
                name: "Sorular");

            migrationBuilder.DropTable(
                name: "Sinavlar");

            migrationBuilder.DropTable(
                name: "Dersler");

            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropTable(
                name: "Programlar");
        }
    }
}
