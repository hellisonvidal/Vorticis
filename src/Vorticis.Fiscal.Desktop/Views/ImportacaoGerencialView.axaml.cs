using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Vorticis.Fiscal.Desktop.ViewModels;

namespace Vorticis.Fiscal.Desktop.Views;

public partial class ImportacaoGerencialView : UserControl
{
    public ImportacaoGerencialView() => InitializeComponent();

    private async void SelecionarArquivo(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ImportacaoGerencialViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;
        try
        {
            var arquivos = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Selecionar pacote do Vorticis Gerencial (.zip)",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("Pacote Vorticis Gerencial (*.zip)") { Patterns = ["*.zip"] }],
            });
            if (arquivos.Count > 0 && arquivos[0].TryGetLocalPath() is { } caminho)
                await vm.CarregarArquivoAsync(caminho);
        }
        catch (Exception ex) { vm.Erros.Add($"Não foi possível ler o arquivo: {ex.Message}"); }
    }
}
