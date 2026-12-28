using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorticis.Application.Relatorios;
using Vorticis.Domain.Comum;
using Vorticis.Domain.Seguranca;
using Vorticis.Fiscal.Reinf;

namespace Vorticis.Fiscal.Desktop.ViewModels;

/// <summary>
/// Apuração › Obrigações › EFD-Reinf (Lucros R-4000): registro de distribuição de lucros e dividendos aos sócios (individual ou
/// por rateio societário), geração e exportação dos XMLs R-4010/R-4020/R-4099 e informe anual por sócio.
/// </summary>
public partial class ReinfLucrosViewModel(IContexto contexto) : RelatorioFiscalViewModel(contexto)
{
    public ObservableCollection<SocioLucro> Socios { get; } = [];
    public ObservableCollection<DistribuicaoLucro> Distribuicoes { get; } = [];
    public ObservableCollection<EventoReinf> Eventos { get; } = [];

    [ObservableProperty] private int _ano = DateTime.Today.Year;
    [ObservableProperty] private DateTime? _competencia = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime? _dataPagamento = DateTime.Today;
    [ObservableProperty] private SocioLucro? _socioSelecionado;
    [ObservableProperty] private string _valor = "";
    [ObservableProperty] private string _observacao = "";
    [ObservableProperty] private DistribuicaoLucro? _distribuicaoSelecionada;
    [ObservableProperty] private int _ambienteIndice; // 0 = Produção restrita (2), 1 = Produção (1)
    [ObservableProperty] private string _resumo = "";

    public static IReadOnlyList<string> Ambientes { get; } = ["Produção restrita (testes)", "Produção (oficial)"];
    public bool PodeApurar => Contexto.Pode(Permissao.FiscalApurar);

    protected override string TituloRelatorio => $"Informe anual de lucros distribuídos · {Ano}";
    protected override string Parametros => $"Ano-calendário {Ano} · EFD-Reinf (natureza 12001)";
    protected override string NomeArquivo => $"informe_lucros_reinf_{Ano}";
    protected override bool Paisagem => false;

    public override void AtualizarPermissoes()
    {
        base.AtualizarPermissoes();
        OnPropertyChanged(nameof(PodeApurar));
    }

    partial void OnAnoChanged(int value) => _ = CarregarAsync();
    partial void OnCompetenciaChanged(DateTime? value) => _ = CarregarEventosAsync();

    public Task CarregarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var rs = await app.Fiscal().ReinfLucros.ListarSociosAsync(empresa, usuario);
        if (rs.Sucesso)
        {
            var idSocio = SocioSelecionado?.Id;
            Socios.Clear();
            foreach (var s in rs.Valor!) Socios.Add(s);
            SocioSelecionado = Socios.FirstOrDefault(s => s.Id == idSocio) ?? Socios.FirstOrDefault();
        }
        var rd = await app.Fiscal().ReinfLucros.ListarAsync(empresa, Ano, usuario);
        if (!rd.Sucesso) { MostrarResultado(rd, ""); return; }
        Distribuicoes.Clear();
        foreach (var d in rd.Valor!) Distribuicoes.Add(d);
        Resumo = $"{Distribuicoes.Count} lançamento(s) em {Ano} · Total distribuído: R$ {Formato.Moeda(Distribuicoes.Sum(x => x.Valor))}";
        AtualizarInforme();
        await CarregarEventosInternoAsync(app, empresa, usuario);
    });

    private Task CarregarEventosAsync() => ExecutarAsync(CarregarEventosInternoAsync);

    private async Task CarregarEventosInternoAsync(VorticisApp app, long empresa, long usuario)
    {
        var comp = Competencia is { } dt ? new DateOnly(dt.Year, dt.Month, 1) : new DateOnly(Ano, DateTime.Today.Month, 1);
        var re = await app.Fiscal().ReinfLucros.ListarEventosAsync(empresa, comp, usuario);
        if (!re.Sucesso) return;
        Eventos.Clear();
        foreach (var e in re.Valor!) Eventos.Add(e);
    }

    private void AtualizarInforme()
    {
        var informe = RegrasReinfLucros.ConsolidarInforme([.. Distribuicoes]);
        var linhas = informe.Select(i => new LinhaRelatorio([i.Nome, i.TipoPessoa == 'J' ? "PJ" : "PF", i.CpfCnpj ?? "", (long)i.Pagamentos, i.TotalAnual])).ToList();
        linhas.Add(new LinhaRelatorio(["Total distribuído no ano", null, null, (long)informe.Sum(x => x.Pagamentos), informe.Sum(x => x.TotalAnual)], true));
        Mostrar(new TabelaRelatorio($"Informe anual de lucros distribuídos · {Ano}",
            [new("Sócio", TipoColuna.Texto, 6), new("Tipo", TipoColuna.Texto, 1.5), new("CPF/CNPJ", TipoColuna.Texto, 3.5), new("Pagamentos", TipoColuna.Inteiro, 2), new("Total (R$)", TipoColuna.Valor, 3)],
            linhas, "Lucros e dividendos pagos aos sócios (EFD-Reinf série R-4000, natureza 12001)."));
    }

    [RelayCommand]
    private Task LancarIndividualAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (SocioSelecionado is not { } socio) { Erros.Add("Selecione o sócio (ou cadastre os sócios em Cadastros › Empresas)."); return; }
        if (Formato.LerValor(Valor) is not { } v || v <= 0) { Erros.Add("Informe um valor maior que zero."); return; }
        var comp = Competencia is { } c ? new DateOnly(c.Year, c.Month, 1) : new DateOnly(Ano, DateTime.Today.Month, 1);
        var dp = DataPagamento is { } d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(DateTime.Today);
        var r = await app.Fiscal().ReinfLucros.LancarAsync(empresa, socio.Id, comp, dp, v, Observacao, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        (Valor, Observacao) = ("", "");
        Ano = dp.Year;
        await CarregarAsync();
        Mensagem = $"Distribuição de R$ {Formato.Moeda(v)} registrada para {socio.Nome}.";
    }, Permissao.FiscalApurar);

    [RelayCommand]
    private Task DistribuirPorParticipacaoAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Formato.LerValor(Valor) is not { } v || v <= 0) { Erros.Add("Informe o valor total de lucros a distribuir."); return; }
        var comp = Competencia is { } c ? new DateOnly(c.Year, c.Month, 1) : new DateOnly(Ano, DateTime.Today.Month, 1);
        var dp = DataPagamento is { } d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(DateTime.Today);
        if (!await Contexto.ConfirmarAsync("Distribuir lucros por participação",
                $"Ratear R$ {Formato.Moeda(v)} entre os sócios cadastrados (pagamento em {dp:dd/MM/yyyy}) proporcionalmente ao % de participação?",
                "Distribuir", "Cancelar")) return;
        var r = await app.Fiscal().ReinfLucros.LancarRateioAsync(empresa, comp, dp, v, Observacao, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        (Valor, Observacao) = ("", "");
        Ano = dp.Year;
        await CarregarAsync();
        Mensagem = $"Lucro total de R$ {Formato.Moeda(v)} distribuído entre {r.Valor} sócio(s).";
    }, Permissao.FiscalApurar);

    [RelayCommand]
    private Task ExcluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (DistribuicaoSelecionada is not { } item) { Erros.Add("Selecione o lançamento de lucro na lista."); return; }
        if (!await Contexto.ConfirmarAsync("Excluir distribuição de lucro",
                $"Excluir o pagamento de R$ {Formato.Moeda(item.Valor)} para {item.SocioNome} em {item.DataPagamento:dd/MM/yyyy}?",
                "Excluir", "Cancelar")) return;
        var r = await app.Fiscal().ReinfLucros.ExcluirAsync(empresa, item.Id, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await CarregarAsync();
        Mensagem = "Registro excluído.";
    }, Permissao.FiscalApurar);

    [RelayCommand]
    private Task GerarEventosAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var comp = Competencia is { } c ? new DateOnly(c.Year, c.Month, 1) : new DateOnly(Ano, DateTime.Today.Month, 1);
        var amb = AmbienteIndice == 1 ? 1 : 2;
        var r = await app.Fiscal().ReinfLucros.GerarEventosAsync(empresa, comp, amb, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        foreach (var a in r.Valor!.Avisos) Erros.Add(a);
        await CarregarEventosInternoAsync(app, empresa, usuario);
        Mensagem = $"{r.Valor.Gerados} evento(s) EFD-Reinf gerado(s) para {comp:MM/yyyy} ({(amb == 1 ? "Produção" : "Produção restrita")}).";
    }, Permissao.FiscalApurar);

    [RelayCommand]
    private Task ExportarXmlsAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var comp = Competencia is { } c ? new DateOnly(c.Year, c.Month, 1) : new DateOnly(Ano, DateTime.Today.Month, 1);
        var r = await app.Fiscal().ReinfLucros.ExportarZipAsync(empresa, comp, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        var caminho = ArquivosGerados.Salvar($"efd_reinf_r4000_{comp:yyyy_MM}.zip", r.Valor!);
        await CarregarEventosInternoAsync(app, empresa, usuario);
        Mensagem = $"XMLs da EFD-Reinf exportados: {caminho}";
    }, Permissao.FiscalApurar);
}
