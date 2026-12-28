using Avalonia.Controls;
using Avalonia.Interactivity;
using Vorticis.Desktop.Comum.ViewModels;

namespace Vorticis.Desktop.Comum.Views;

public partial class ConexaoView : UserControl
{
    public ConexaoView() => InitializeComponent();

    private async void CopiarDiagnostico_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ConexaoViewModel vm || TopLevel.GetTopLevel(this)?.Clipboard is not { } area) return;
        try
        {
            await area.SetTextAsync(vm.Diagnostico);
            vm.Mensagem = "Diagnóstico copiado para a área de transferência.";
        }
        catch (Exception ex) { vm.Erros.Add($"Não foi possível copiar para a área de transferência: {ex.Message}"); }
    }
}
