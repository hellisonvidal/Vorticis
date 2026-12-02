using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using E = Vorticis.Escritorio.Desktop;
using R = Vorticis.Erp.Desktop;
using K = Vorticis.Condominio.Desktop;

namespace Vorticis.Desktop.Tests;

/// <summary>As telas dos módulos Escritório, ERP e Condomínio carregam (XAML com bindings compilados) e renderizam sem exceção.</summary>
public class NovosModulosViewsTests(SessaoHeadless headless)
{
    private static async Task<T> ForaDaSessao<T>(Task<T> tarefa)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = tarefa.ContinueWith(t => { if (t.IsFaulted) tcs.SetException(t.Exception!.InnerExceptions); else tcs.SetResult(t.Result); }, TaskScheduler.Default);
        return await tcs.Task;
    }

    internal static IEnumerable<(object Vm, UserControl View)> Telas()
    {
        var esc = new E.MainViewModel();
        yield return (new E.ViewModels.CarteiraViewModel(esc), new E.Views.CarteiraView());
        yield return (new E.ViewModels.TarefasViewModel(esc), new E.Views.TarefasView());
        yield return (new E.ViewModels.ProtocolosViewModel(esc), new E.Views.ProtocolosView());
        yield return (new E.ViewModels.ClientesEscritorioViewModel(esc), new E.Views.ClientesView());
        yield return (new E.ViewModels.ContratosViewModel(esc), new E.Views.ContratosView());
        yield return (new E.ViewModels.RelHonorariosViewModel(esc), new E.Views.RelatorioEscritorioView());
        yield return (new E.ViewModels.RelProdutividadeViewModel(esc), new E.Views.RelatorioEscritorioView());
        yield return (new E.ViewModels.RelCertificadosViewModel(esc), new E.Views.RelatorioEscritorioView());
        yield return (new E.ViewModels.HonorariosViewModel(esc), new E.Views.HonorariosView());
        var erp = new R.MainViewModel();
        yield return (new R.ViewModels.PainelViewModel(erp), new R.Views.PainelView());
        yield return (new R.ViewModels.PedidosVendaViewModel(erp), new R.Views.PedidosView());
        yield return (new R.ViewModels.PedidosCompraViewModel(erp), new R.Views.PedidosView());
        yield return (new R.ViewModels.EstoqueViewModel(erp), new R.Views.EstoqueView());
        yield return (new R.ViewModels.VeiculosViewModel(erp), new R.Views.VeiculosView());
        yield return (new R.ViewModels.TransporteViewModel(erp), new R.Views.TransporteView());
        var cond = new K.MainViewModel();
        yield return (new K.ViewModels.UnidadesViewModel(cond), new K.Views.UnidadesView());
        yield return (new K.ViewModels.TaxasViewModel(cond), new K.Views.TaxasView());
        yield return (new K.ViewModels.CobrancasViewModel(cond), new K.Views.CobrancasView());
        yield return (new K.ViewModels.DespesasViewModel(cond), new K.Views.DespesasView());
        yield return (new K.ViewModels.ReservasViewModel(cond), new K.Views.ReservasView());
        yield return (new K.ViewModels.OcorrenciasViewModel(cond), new K.Views.OcorrenciasView());
        yield return (new K.ViewModels.PrestacaoViewModel(cond), new K.Views.PrestacaoView());
        yield return (new K.ViewModels.RateioViewModel(cond), new K.Views.RateioView());
        yield return (new K.ViewModels.AtasAssembleiaViewModel(cond), new K.Views.AtasAssembleiaView());
        // telas novas do lote: cadastros financeiros (casco), resumos e baixas (Fiscal) e depreciação (Contábil)
        var contabil = new Vorticis.Desktop.ViewModels.MainViewModel();
        var fiscal = new Vorticis.Fiscal.Desktop.MainViewModel();
        yield return (new Vorticis.Desktop.Comum.ViewModels.ContasBancariasViewModel(contabil), new Vorticis.Desktop.Comum.Views.ContasBancariasView());
        yield return (new Vorticis.Desktop.Comum.ViewModels.FormasPagamentoViewModel(fiscal), new Vorticis.Desktop.Comum.Views.FormasPagamentoView());
        yield return (new Vorticis.Fiscal.Desktop.ViewModels.ResumoVendasViewModel(fiscal), new Vorticis.Fiscal.Desktop.Views.ResumoNotasView());
        yield return (new Vorticis.Fiscal.Desktop.ViewModels.RelRecebimentosViewModel(fiscal), new Vorticis.Fiscal.Desktop.Views.RelatorioBaixasView());
        yield return (new Vorticis.Desktop.ViewModels.ValorDepreciadoViewModel(contabil), new Vorticis.Desktop.Views.RelatorioDepreciacaoView());
        yield return (new R.ViewModels.MonitorNotasViewModel(erp), new R.Views.MonitorNotasView());
        yield return (new R.ViewModels.MonitorCobrancasViewModel(erp), new R.Views.MonitorCobrancasView());
        yield return (new R.ViewModels.ExportacaoContabilidadeViewModel(erp), new R.Views.ExportacaoContabilidadeView());
        yield return (new Vorticis.Fiscal.Desktop.ViewModels.ImportacaoGerencialViewModel(fiscal), new Vorticis.Fiscal.Desktop.Views.ImportacaoGerencialView());
    }

    [Fact]
    public async Task Telas_dos_novos_modulos_renderizam()
    {
        var ok = await ForaDaSessao(headless.Sessao.Dispatch(async () =>
        {
            foreach (var (vm, view) in Telas())
            {
                view.DataContext = vm;
                var janela = new Window { Content = view, Width = 1280, Height = 760 };
                janela.Show();
                Dispatcher.UIThread.RunJobs();
                Assert.NotNull(janela.CaptureRenderedFrame());
                janela.Close();
            }
            await Task.CompletedTask;
            return true;
        }, TestContext.Current.CancellationToken));
        Assert.True(ok);
    }

    [Fact]
    public async Task Limpeza_de_formularios_modulos_e_janelas_de_ficha_preservam_estado_e_visibilidade()
    {
        var ok = await ForaDaSessao(headless.Sessao.Dispatch(async () =>
        {
            await Task.CompletedTask;
            var esc = new E.MainViewModel();
            var erp = new R.MainViewModel();
            var cond = new K.MainViewModel();
            var fiscal = new Vorticis.Fiscal.Desktop.MainViewModel();

            // 1. Clientes do Escritório preservam ModFrota do cadastro compartilhado
            var clientes = new E.ViewModels.ClientesEscritorioViewModel(esc);
            var pessoaFrota = new Vorticis.Escritorio.PessoaEscritorio(
                10, 1, true, false, "Transportadora Alfa", "12345678000195", "Lucro Presumido", null, null, null, null, "São Paulo", "SP", true, null,
                EmpresaVinculadaId: 5, Modulos: Vorticis.Application.Cadastros.ModulosEmpresa.Contabil | Vorticis.Application.Cadastros.ModulosEmpresa.Frota);
            clientes.Selecionado = new E.ViewModels.PessoaLinha(pessoaFrota);
            Assert.True(clientes.ModContabil);
            Assert.True(clientes.ModFrota);

            // 2. ERP: EhOrcamentoGravado só aparece em orçamentos gravados; Transporte limpa Tipo/Série/UFs ao incluir novo
            var vendas = new R.ViewModels.PedidosVendaViewModel(erp);
            Assert.False(vendas.EhOrcamentoGravado);
            vendas.Selecionado = new R.ViewModels.PedidoLinha(new Vorticis.Erp.Pedido(
                1, Vorticis.Erp.TipoPedido.Venda, 10, new DateOnly(2026, 5, 1), 1, Vorticis.Erp.SituacaoPedido.Orcamento, 1, 30, null, null, []));
            Assert.True(vendas.EhOrcamentoGravado);
            vendas.Selecionado = new R.ViewModels.PedidoLinha(new Vorticis.Erp.Pedido(
                2, Vorticis.Erp.TipoPedido.Venda, 11, new DateOnly(2026, 5, 1), 1, Vorticis.Erp.SituacaoPedido.Aberto, 1, 30, null, null, []));
            Assert.False(vendas.EhOrcamentoGravado);
            vendas.NovoCommand.Execute(null);
            Assert.False(vendas.EhOrcamentoGravado);

            var transp = new R.ViewModels.TransporteViewModel(erp);
            transp.Selecionado = new R.ViewModels.TransporteLinha(new Vorticis.Erp.DocumentoTransporte(
                1, "MDFE", 50, 2, new DateOnly(2026, 4, 1), null, null, null, "SP", "RJ", null, null, 100m, 500m, 1000m, null, "AUTORIZADO", null));
            Assert.Equal(("MDFE", "2", "SP", "RJ"), (transp.Tipo, transp.Serie, transp.UfInicio, transp.UfFim));
            transp.NovoCommand.Execute(null);
            Assert.Equal(("CTE", "1", "", ""), (transp.Tipo, transp.Serie, transp.UfInicio, transp.UfFim));

            // 3. Condomínio: Nova unidade/taxa/ocorrência restaura padrões e seleção de cobrança paga limpa encargos anteriores
            var unidades = new K.ViewModels.UnidadesViewModel(cond);
            unidades.Selecionada = new K.ViewModels.UnidadeLinha(new Vorticis.Condominio.Unidade(1, "B", "102", "SALA", 0.05m, 45m, null, null, false, true));
            Assert.Equal(("B", "SALA"), (unidades.Bloco, unidades.Tipo));
            unidades.NovaCommand.Execute(null);
            Assert.Equal(("", "APARTAMENTO"), (unidades.Bloco, unidades.Tipo));

            var taxas = new K.ViewModels.TaxasViewModel(cond);
            taxas.Selecionada = new K.ViewModels.TaxaLinha(new Vorticis.Condominio.Taxa(1, "Obra", Vorticis.Condominio.Rateio.Igual, 200m, new DateOnly(2022, 1, 1), null, true));
            taxas.NovaCommand.Execute(null);
            Assert.Equal(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), taxas.Inicio);

            var ocorr = new K.ViewModels.OcorrenciasViewModel(cond);
            ocorr.Selecionada = new K.ViewModels.OcorrenciaLinha(new Vorticis.Condominio.Ocorrencia(1, null, null, new DateOnly(2026, 5, 1), "MULTA", "Barulho", null, "ABERTA", null));
            Assert.Equal("MULTA", ocorr.Tipo);
            ocorr.NovaCommand.Execute(null);
            Assert.Equal("RECLAMACAO", ocorr.Tipo);

            var cobr = new K.ViewModels.CobrancasViewModel(cond) { Multa = "10,00", Juros = "5,00", Desconto = "2,00" };
            cobr.Selecionada = new K.ViewModels.CobrancaLinha(new Vorticis.Condominio.Cobranca(
                1, 1, "101", new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 10), 500m, "PAGA", new DateOnly(2026, 5, 10), 0m, 0m, 0m, 500m, "João", []));
            Assert.Equal(("", "", ""), (cobr.Multa, cobr.Juros, cobr.Desconto));

            // 4. Fiscal: Inventário recalcula Total ao alterar itens já carregados e limpa ContaContabil em Novo
            var inv = new Vorticis.Fiscal.Desktop.ViewModels.InventarioViewModel(fiscal);
            inv.Selecionado = new Vorticis.Fiscal.Desktop.ViewModels.InventarioLinha(new Vorticis.Fiscal.Sped.Inventario(
                1, new DateOnly(2025, 12, 31), "01", new DateOnly(2026, 2, 1), "1.1.04.01",
                [new Vorticis.Fiscal.Sped.ItemInventario(10, 1, "Caderno", "UN", 2m, 15m, 30m)]));
            Assert.Contains("30,00", inv.Total);
            inv.Itens[0].Quantidade = "4";
            Assert.Contains("60,00", inv.Total);
            inv.NovoCommand.Execute(null);
            Assert.Equal("", inv.ContaContabil);

            // 5. Ficha de cliente mantém erros visíveis na aba Contrato; ficha de protocolo não sobrepõe botões em janela baixa
            clientes.Erros.Add("Erro de teste visível em qualquer aba");
            var fichaCliente = new E.Views.ClienteFichaView { DataContext = clientes };
            var janCliente = new Window { Content = fichaCliente, Width = 820, Height = 600 };
            janCliente.Show();
            fichaCliente.FindControl<TabControl>("AbasCliente")!.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            janCliente.UpdateLayout();
            Assert.NotNull(janCliente.CaptureRenderedFrame());
            janCliente.Close();

            var prot = new E.ViewModels.ProtocolosViewModel(esc);
            prot.Erros.Add("Escolha o cliente.");
            var fichaProt = new E.Views.ProtocoloFichaView { DataContext = prot };
            var janProt = new Window { Content = fichaProt, Width = 560, Height = 320 };
            janProt.Show();
            Dispatcher.UIThread.RunJobs();
            janProt.UpdateLayout();
            var btnReg = fichaProt.FindControl<Button>("FichaRegistrar")!;
            Assert.True(btnReg.TranslatePoint(new Avalonia.Point(0, btnReg.Bounds.Height), fichaProt)!.Value.Y <= fichaProt.Bounds.Height + 0.5);
            janProt.Close();

            return true;
        }, TestContext.Current.CancellationToken));
        Assert.True(ok);
    }
}
