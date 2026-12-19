using Avalonia.Controls;
using Avalonia.Input;
using Vorticis.Desktop.Comum.Views;
using Vorticis.Escritorio.Desktop.ViewModels;

namespace Vorticis.Escritorio.Desktop.Views;

/// <summary>Financeiro › Honorários: duplo clique ou Enter abre a baixa; as linhas selecionadas vão para Baixar e Excluir.</summary>
public partial class HonorariosView : UserControl
{
    public HonorariosView()
    {
        InitializeComponent();
        ListaCobrancas.DoubleTapped += (_, _) => (DataContext as HonorariosViewModel)?.BaixarCommand.Execute(null);
        ListaCobrancas.SelectionChanged += (_, _) =>
        {
            if (DataContext is HonorariosViewModel vm) vm.Marcadas = [.. ListaCobrancas.SelectedItems.OfType<CobrancaLinha>()];
        };
        ListaCobrancas.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && DataContext is HonorariosViewModel { TemSelecionada: true } vm) { vm.BaixarCommand.Execute(null); e.Handled = true; }
        };
    }
}

/// <summary>Ponto da tela que abre a janela "Novo honorário" / "Cobrança avulsa" (DataContext: LancamentoCobrancaViewModel).</summary>
public sealed class LancamentoCobrancaHost : UserControl
{
    public LancamentoCobrancaHost() => FichaPopup.Ligar(this, () => new LancamentoCobrancaView(), 640, 680);
}

/// <summary>Ponto da tela que abre a janela "Baixar cobrança(s)" (DataContext: BaixaCobrancaViewModel).</summary>
public sealed class BaixaCobrancaHost : UserControl
{
    public BaixaCobrancaHost() => FichaPopup.Ligar(this, () => new BaixaCobrancaView(), 600, 520);
}

/// <summary>Ponto da tela que abre a janela "Renegociar parcela(s)" (DataContext: RenegociacaoCobrancaViewModel).</summary>
public sealed class RenegociacaoCobrancaHost : UserControl
{
    public RenegociacaoCobrancaHost() => FichaPopup.Ligar(this, () => new RenegociacaoCobrancaView(), 660, 580);
}
