using System.Globalization;
using System.Net;
using System.Text;
using BrasDeFrereApp.Models;

namespace BrasDeFrereApp.Services;

public class InvoiceGeneratorService
{
    private static readonly CultureInfo FrenchCulture = new("fr-CA");

    public string BuildPlainTextInvoice(MovingJob job)
    {
        var invoiceNum = job.EnsureInvoiceNumber();
        var invoiceDate = (job.InvoiceDate ?? DateTime.Today).ToString("d MMMM yyyy", FrenchCulture);
        var moveDate = job.Date.ToString("d MMMM yyyy", FrenchCulture);

        var sb = new StringBuilder();
        sb.AppendLine("========================================");
        sb.AppendLine("BRAS DE FRÈRE — SERVICES DE DÉMÉNAGEMENT");
        sb.AppendLine($"FACTURE N° {invoiceNum}");
        sb.AppendLine("========================================");
        sb.AppendLine($"Date de facturation : {invoiceDate}");
        sb.AppendLine($"Date du déménagement : {moveDate} à {job.FormattedTime}");
        if (!string.IsNullOrWhiteSpace(job.InvoiceStatus))
            sb.AppendLine($"Statut : {job.InvoiceStatus}");
        sb.AppendLine();

        sb.AppendLine("CLIENT");
        sb.AppendLine($"Nom : {job.ClientName}");
        if (!string.IsNullOrWhiteSpace(job.ClientPhone))
            sb.AppendLine($"Téléphone : {job.ClientPhone}");
        if (!string.IsNullOrWhiteSpace(job.ClientEmail))
            sb.AppendLine($"Courriel : {job.ClientEmail}");
        if (!string.IsNullOrWhiteSpace(job.HomeAddress))
            sb.AppendLine($"Domicile : {job.HomeAddress}");
        if (!string.IsNullOrWhiteSpace(job.PickupAddress))
            sb.AppendLine($"Départ : {job.PickupAddress}");
        if (!string.IsNullOrWhiteSpace(job.DropoffAddress))
            sb.AppendLine($"Arrivée : {job.DropoffAddress}");
        if (!string.IsNullOrWhiteSpace(job.PaymentMethod))
            sb.AppendLine($"Paiement : {job.PaymentMethod}");
        sb.AppendLine();

        sb.AppendLine("MEUBLES À DÉMÉNAGER");
        if (job.FurnitureItems.Count == 0)
        {
            sb.AppendLine("- Aucun meuble listé");
        }
        else
        {
            foreach (var item in job.FurnitureItems)
            {
                var dim = item.HasDimensions ? $" | {item.LengthCm:0.#}×{item.WidthCm:0.#}×{item.HeightCm:0.#} cm" : string.Empty;
                sb.AppendLine($"- {item.Quantity}× {item.Name} ({item.TotalWeightKg:0.#} kg{dim}) : {item.TotalPrice:0.00} $");
            }
        }

        sb.AppendLine();
        sb.AppendLine($"Charge totale : {job.TotalFurnitureCount} meuble(s) • {job.TotalWeightKg:0.#} kg" +
                      (job.TotalVolumeM3 > 0 ? $" • {job.TotalVolumeM3:0.##} m³" : string.Empty));
        sb.AppendLine("----------------------------------------");
        sb.AppendLine($"Sous-total meubles  : {job.TotalPrice:0.00} $");
        if (job.TravelFee > 0)
            sb.AppendLine($"Frais déplacement   : {job.TravelFee:0.00} $");
        if (job.Discount > 0)
            sb.AppendLine($"Rabais              : -{job.Discount:0.00} $");
        sb.AppendLine($"Sous-total          : {job.SubtotalBeforeTax:0.00} $");

        if (job.ApplyTaxes)
        {
            sb.AppendLine($"TPS (5 %)           : {job.TpsAmount:0.00} $");
            sb.AppendLine($"TVQ (9,975 %)       : {job.TvqAmount:0.00} $");
        }

        sb.AppendLine("========================================");
        sb.AppendLine($"TOTAL À PAYER       : {job.GrandTotal:0.00} $");
        sb.AppendLine("========================================");

        if (!string.IsNullOrWhiteSpace(job.Notes))
        {
            sb.AppendLine();
            sb.AppendLine($"Notes : {job.Notes}");
        }

        sb.AppendLine();
        sb.AppendLine("Merci de faire confiance à Bras de Frère!");
        return sb.ToString();
    }

    public string BuildHtmlInvoice(MovingJob job)
    {
        var invoiceNum = WebUtility.HtmlEncode(job.EnsureInvoiceNumber());
        var invoiceDate = WebUtility.HtmlEncode((job.InvoiceDate ?? DateTime.Today).ToString("d MMMM yyyy", FrenchCulture));
        var moveDate = WebUtility.HtmlEncode($"{job.Date.ToString("d MMMM yyyy", FrenchCulture)} à {job.FormattedTime}");
        var status = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(job.InvoiceStatus) ? "Brouillon" : job.InvoiceStatus);

        var rows = new StringBuilder();
        if (job.FurnitureItems.Count == 0)
        {
            rows.AppendLine("<tr><td colspan=\"5\" style=\"text-align:center;color:#64748B;padding:16px;\">Aucun meuble listé</td></tr>");
        }
        else
        {
            foreach (var item in job.FurnitureItems)
            {
                var name = WebUtility.HtmlEncode(item.Name);
                var dims = item.HasDimensions
                    ? $"<div class=\"sub\">{item.LengthCm:0.#} × {item.WidthCm:0.#} × {item.HeightCm:0.#} cm ({item.TotalVolumeM3:0.##} m³)</div>"
                    : string.Empty;

                rows.AppendLine($"""
                <tr>
                    <td><strong>{name}</strong>{dims}</td>
                    <td class="num">{item.TotalWeightKg:0.#} kg</td>
                    <td class="num">{item.Quantity}</td>
                    <td class="num">{item.UnitPrice:0.00} $</td>
                    <td class="num"><strong>{item.TotalPrice:0.00} $</strong></td>
                </tr>
                """);
            }
        }

        var extraRows = new StringBuilder();
        if (job.TravelFee > 0)
            extraRows.AppendLine($"<div class=\"total-row\"><span>Frais de déplacement</span><span>{job.TravelFee:0.00} $</span></div>");
        if (job.Discount > 0)
            extraRows.AppendLine($"<div class=\"total-row\"><span>Rabais</span><span>-{job.Discount:0.00} $</span></div>");

        var taxRows = job.ApplyTaxes
            ? $"""
              <div class="total-row"><span>TPS (5 %)</span><span>{job.TpsAmount:0.00} $</span></div>
              <div class="total-row"><span>TVQ (9,975 %)</span><span>{job.TvqAmount:0.00} $</span></div>
              """
            : string.Empty;

        var notesBlock = !string.IsNullOrWhiteSpace(job.Notes)
            ? $"<div class=\"notes\"><strong>Notes :</strong> {WebUtility.HtmlEncode(job.Notes)}</div>"
            : string.Empty;

        string OptLine(string label, string value) =>
            string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : $"<div><span class=\"lbl\">{WebUtility.HtmlEncode(label)} :</span> {WebUtility.HtmlEncode(value)}</div>";

        return $$"""
        <!DOCTYPE html>
        <html lang="fr">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <title>Facture {{invoiceNum}} — Bras de Frère</title>
            <style>
                body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif; color: #0F172A; background: #F8FAFC; margin: 0; padding: 24px; }
                .sheet { max-width: 780px; margin: 0 auto; background: #FFFFFF; border-radius: 14px; border: 1px solid #E2E8F0; overflow: hidden; }
                .header { background: #1E3A5F; color: #FFFFFF; padding: 28px 32px; display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; }
                .brand h1 { margin: 0; font-size: 24px; letter-spacing: 0.3px; }
                .brand p { margin: 4px 0 0; color: #CBD5E1; font-size: 13px; }
                .meta { text-align: right; font-size: 13px; }
                .meta .inv-num { font-size: 18px; font-weight: 700; color: #FDBA74; }
                .badge { display: inline-block; margin-top: 6px; padding: 3px 10px; border-radius: 999px; background: #EA580C; color: #FFFFFF; font-size: 11px; font-weight: 700; }
                .content { padding: 28px 32px; }
                .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 24px; }
                .box { background: #F8FAFC; border: 1px solid #E2E8F0; border-radius: 10px; padding: 14px 16px; font-size: 13px; line-height: 1.6; }
                .box h2 { margin: 0 0 8px; font-size: 12px; text-transform: uppercase; letter-spacing: 0.6px; color: #1E3A5F; }
                .lbl { color: #64748B; font-weight: 600; }
                table { width: 100%; border-collapse: collapse; margin-top: 8px; font-size: 13px; }
                th { text-align: left; background: #F1F5F9; color: #1E3A5F; padding: 10px 12px; border-bottom: 2px solid #CBD5E1; font-size: 12px; text-transform: uppercase; }
                td { padding: 10px 12px; border-bottom: 1px solid #E2E8F0; vertical-align: top; }
                .num { text-align: right; white-space: nowrap; }
                .sub { font-size: 11px; color: #64748B; margin-top: 2px; }
                .load-summary { margin-top: 12px; font-size: 12px; color: #475569; }
                .totals { margin-top: 20px; margin-left: auto; max-width: 320px; font-size: 14px; }
                .total-row { display: flex; justify-content: space-between; padding: 5px 0; color: #334155; }
                .grand-total { display: flex; justify-content: space-between; margin-top: 8px; padding: 12px 14px; background: #1E3A5F; color: #FFFFFF; border-radius: 10px; font-size: 17px; font-weight: 700; }
                .grand-total span:last-child { color: #FDBA74; }
                .notes { margin-top: 20px; padding: 12px 14px; background: #FFF7ED; border-left: 4px solid #EA580C; border-radius: 6px; font-size: 13px; }
                .footer { text-align: center; padding: 18px; font-size: 12px; color: #64748B; border-top: 1px solid #E2E8F0; }
                @media print {
                    body { background: #FFFFFF; padding: 0; }
                    .sheet { border: none; border-radius: 0; }
                }
            </style>
        </head>
        <body>
            <div class="sheet">
                <div class="header">
                    <div class="brand">
                        <h1>Bras de Frère</h1>
                        <p>Services de déménagement</p>
                    </div>
                    <div class="meta">
                        <div class="inv-num">FACTURE {{invoiceNum}}</div>
                        <div>Date : {{invoiceDate}}</div>
                        <span class="badge">{{status}}</span>
                    </div>
                </div>
                <div class="content">
                    <div class="grid">
                        <div class="box">
                            <h2>Client</h2>
                            <div><strong>{{WebUtility.HtmlEncode(job.ClientName)}}</strong></div>
                            {{OptLine("Téléphone", job.ClientPhone)}}
                            {{OptLine("Courriel", job.ClientEmail)}}
                            {{OptLine("Domicile", job.HomeAddress)}}
                        </div>
                        <div class="box">
                            <h2>Détails du déménagement</h2>
                            <div><span class="lbl">Date :</span> {{moveDate}}</div>
                            {{OptLine("Départ", job.PickupAddress)}}
                            {{OptLine("Arrivée", job.DropoffAddress)}}
                            {{OptLine("Paiement", job.PaymentMethod)}}
                        </div>
                    </div>

                    <table>
                        <thead>
                            <tr>
                                <th>Meuble / Description</th>
                                <th class="num">Poids</th>
                                <th class="num">Qté</th>
                                <th class="num">Prix unit.</th>
                                <th class="num">Total</th>
                            </tr>
                        </thead>
                        <tbody>
                            {{rows}}
                        </tbody>
                    </table>

                    <div class="load-summary">
                        Charge totale : <strong>{{job.TotalFurnitureCount}} meuble(s)</strong> • <strong>{{job.TotalWeightKg:0.#}} kg</strong>{{(job.TotalVolumeM3 > 0 ? $" • <strong>{job.TotalVolumeM3:0.##} m³</strong>" : string.Empty)}}
                    </div>

                    <div class="totals">
                        <div class="total-row"><span>Sous-total meubles</span><span>{{job.TotalPrice:0.00}} $</span></div>
                        {{extraRows}}
                        <div class="total-row" style="border-top:1px solid #E2E8F0;padding-top:8px;margin-top:4px;"><strong>Sous-total avant taxes</strong><strong>{{job.SubtotalBeforeTax:0.00}} $</strong></div>
                        {{taxRows}}
                        <div class="grand-total"><span>Total à payer</span><span>{{job.GrandTotal:0.00}} $</span></div>
                    </div>

                    {{notesBlock}}
                </div>
                <div class="footer">
                    Merci de faire confiance à Bras de Frère!
                </div>
            </div>
        </body>
        </html>
        """;
    }

    public async Task<string> SaveHtmlInvoiceToCacheAsync(MovingJob job)
    {
        var invoiceNum = job.EnsureInvoiceNumber();
        var safeFileName = $"Facture_{invoiceNum}.html".Replace(' ', '_');
        var filePath = Path.Combine(FileSystem.CacheDirectory, safeFileName);
        var html = BuildHtmlInvoice(job);
        await File.WriteAllTextAsync(filePath, html, Encoding.UTF8);
        return filePath;
    }
}
