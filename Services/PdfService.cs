using ECommerceApp.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace ECommerceApp.Services
{
    public class PdfService : IPdfService
    {
        public byte[] GenerateFacture(Commande commande)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(50);
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("FACTURE").FontSize(24).SemiBold().FontColor(Colors.Green.Medium);
                            col.Item().Text($"N° {commande.IdCommande:D6}").FontSize(14).SemiBold();
                            col.Item().Text($"Date: {commande.DateCommande:dd/MM/yyyy}");
                        });

                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("NatureMarket").FontSize(20).SemiBold().AlignRight();
                            col.Item().Text("Marrakech, Maroc").AlignRight();
                            col.Item().Text("contact@naturemarket.ma").AlignRight();
                        });
                    });

                    page.Content().PaddingVertical(20).Column(col =>
                    {
                        col.Item().PaddingBottom(10).Row(row => {
                            row.RelativeItem().Column(c => {
                                c.Item().Text("Client:").SemiBold();
                                c.Item().Text($"{commande.Utilisateur.Prenom} {commande.Utilisateur.Nom}");
                                c.Item().Text(commande.Utilisateur.Email);
                            });
                            row.RelativeItem().Column(c => {
                                c.Item().Text("Livraison:").SemiBold();
                                c.Item().Text(commande.AdresseLivraisonSnapshot);
                            });
                        });

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(40);
                                columns.RelativeColumn();
                                columns.ConstantColumn(80);
                                columns.ConstantColumn(80);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("#");
                                header.Cell().Element(CellStyle).Text("Produit");
                                header.Cell().Element(CellStyle).Text("Prix Unitaire");
                                header.Cell().Element(CellStyle).Text("Total");

                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                                }
                            });

                            int i = 1;
                            foreach (var line in commande.Lignes)
                            {
                                table.Cell().Element(CellStyle).Text($"{i++}");
                                table.Cell().Element(CellStyle).Text(line.Variante.Produit.Nom);
                                table.Cell().Element(CellStyle).Text($"{line.PrixUnitaire:N2} DH");
                                table.Cell().Element(CellStyle).Text($"{(line.PrixUnitaire * line.Quantite):N2} DH");

                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten3);
                                }
                            }
                        });

                        col.Item().PaddingTop(20).AlignRight().Column(c => {
                            c.Item().Text($"Sous-total: {(commande.MontantTotal - commande.FraisLivraison):N2} DH");
                            c.Item().Text($"Livraison: {commande.FraisLivraison:N2} DH");
                            c.Item().Text($"TOTAL: {commande.MontantTotal:N2} DH").FontSize(16).SemiBold().FontColor(Colors.Green.Medium);
                        });
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span("Page ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        public byte[] GenerateBordereau(Commande commande, string nomLivreur)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(50);
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("BORDEREAU DE LIVRAISON").FontSize(24).SemiBold().FontColor(Colors.Blue.Medium);
                            col.Item().Text($"N° BL-{commande.IdCommande:D6}").FontSize(14).SemiBold();
                        });

                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("NatureMarket").FontSize(20).SemiBold().AlignRight();
                            col.Item().Text($"Date: {DateTime.Now:dd/MM/yyyy}").AlignRight();
                        });
                    });

                    page.Content().PaddingVertical(20).Column(col =>
                    {
                        col.Item().Row(r => {
                            r.RelativeItem().Column(c => {
                                c.Item().Text("Destinataire:").SemiBold();
                                c.Item().Text($"{commande.Utilisateur.Prenom} {commande.Utilisateur.Nom}");
                                c.Item().Text(commande.AdresseLivraisonSnapshot);
                                c.Item().Text($"Tél: {commande.Utilisateur.Telephone}");
                            });
                            r.RelativeItem().Column(c => {
                                c.Item().Text("Livreur:").SemiBold();
                                c.Item().Text(string.IsNullOrEmpty(nomLivreur) ? "A définir" : nomLivreur);
                                c.Item().Text($"Ref. Commande: #{commande.IdCommande}");
                            });
                        });

                        col.Item().PaddingTop(20).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(40);
                                columns.RelativeColumn();
                                columns.ConstantColumn(80);
                                columns.ConstantColumn(80);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("#");
                                header.Cell().Element(CellStyle).Text("Désignation");
                                header.Cell().Element(CellStyle).Text("Quantité");
                                header.Cell().Element(CellStyle).Text("Contrôle");

                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(5).BorderBottom(1);
                                }
                            });

                            int i = 1;
                            foreach (var line in commande.Lignes)
                            {
                                table.Cell().Element(CellStyle).Text($"{i++}");
                                table.Cell().Element(CellStyle).Text(line.Variante.Produit.Nom);
                                table.Cell().Element(CellStyle).AlignCenter().Text($"{line.Quantite}");
                                table.Cell().Element(CellStyle).AlignCenter().Text("[ ]");

                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.PaddingVertical(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten3);
                                }
                            }
                        });

                        col.Item().PaddingTop(40).Row(r => {
                            r.RelativeItem().Column(c => {
                                c.Item().AlignCenter().Text("Sceau NatureMarket");
                                c.Item().PaddingTop(10).Height(60).Border(1).BorderColor(Colors.Grey.Lighten2);
                            });
                            r.ConstantItem(20);
                            r.RelativeItem().Column(c => {
                                c.Item().AlignCenter().Text("Signature Livreur");
                                c.Item().PaddingTop(10).Height(60).Border(1).BorderColor(Colors.Grey.Lighten2);
                            });
                            r.ConstantItem(20);
                            r.RelativeItem().Column(c => {
                                c.Item().AlignCenter().Text("Signature Client");
                                c.Item().PaddingTop(10).Height(60).Border(1).BorderColor(Colors.Grey.Lighten2);
                            });
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
