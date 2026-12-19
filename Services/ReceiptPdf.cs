using Darna.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Darna.Services
{
    // Mise en page du reçu PDF
    public static class ReceiptPdf
    {
        public static byte[] Create(PaymentRow row)
        {
            var payment = row.Payment;
            var month = "—";

            if (payment.Month != null)
            {
                month = payment.Month.Value.ToString("MMMM yyyy");
            }

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A5.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(style => style.FontSize(11));

                    page.Header().PaddingBottom(15).Column(column =>
                    {
                        column.Item().Text("Darna").FontSize(22).Bold().FontColor(Colors.Blue.Darken3);
                        column.Item().Text("Reçu de paiement n° " + row.ReceiptNumber).FontSize(14);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                        });

                        AddLine(table, "Locataire", payment.Contract.Tenant.FullName);
                        AddLine(table, "Logement", payment.Contract.Property.Name);
                        AddLine(table, "Type de paiement", payment.Type.ToString());
                        AddLine(table, "Montant payé", payment.Amount.ToString("0.###") + " DT");
                        AddLine(table, "Date du paiement", payment.PaymentDate.ToString("dd/MM/yyyy"));
                        AddLine(table, "Mois concerné", month);
                        AddLine(table, "Statut", row.Status);
                    });

                    page.Footer().AlignRight().Text("Signature : ______________________");
                });
            });

            return document.GeneratePdf();
        }

        private static void AddLine(TableDescriptor table, string label, string value)
        {
            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(label).Bold();
            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(value);
        }
    }
}
