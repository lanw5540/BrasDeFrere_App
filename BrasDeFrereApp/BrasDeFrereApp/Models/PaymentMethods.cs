namespace BrasDeFrereApp.Models;

public static class PaymentMethods
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        "Comptant",
        "Virement Interac",
        "Carte de crédit",
        "Carte de débit",
        "Chèque",
        "Facture / Entreprise"
    };
}
