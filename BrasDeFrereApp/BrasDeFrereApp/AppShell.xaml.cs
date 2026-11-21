using BrasDeFrereApp.Pages;

namespace BrasDeFrereApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(JobDetailPage), typeof(JobDetailPage));
        Routing.RegisterRoute(nameof(InvoicePage), typeof(InvoicePage));
    }
}
