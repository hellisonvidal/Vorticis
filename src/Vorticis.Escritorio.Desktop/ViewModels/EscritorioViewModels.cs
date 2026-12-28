using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorticis.Application.Relatorios;
using Vorticis.Desktop.Comum;
using Vorticis.Domain.Comum;
using Vorticis.Domain.Seguranca;
using Vorticis.Infra;
using Vorticis.Infra.Relatorios;

namespace Vorticis.Escritorio.Desktop.ViewModels;

public static class EscritorioTelas
{
    public const string Carteira = "escritorio.carteira";
    public const string Tarefas = "escritorio.tarefas";
    public const string Protocolos = "escritorio.protocolos";
    public const string Clientes = "escritorio.clientes";
    public const string Contratos = "escritorio.contratos";
    public const string RelHonorarios = "escritorio.rel.honorarios";
    public const string RelProdutividade = "escritorio.rel.produtividade";
    public const string RelCertificados = "escritorio.rel.certificados";
    public const string Honorarios = "escritorio.honorarios";
}

internal static class Ext
{
    public static ServicoEscritorio Escritorio(this VorticisApp app) => ServicosEscritorio.De(app);
    public static DateOnly Dia(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : DateOnly.FromDateTime(DateTime.Today);
    public static DateTime Dt(DateOnly d) => d.ToDateTime(TimeOnly.MinValue);
    private static readonly System.Globalization.CultureInfo Br = new("pt-BR");
    /// <summary>Data digitada dd/mm/aaaa; null enquanto incompleta ou inválida.</summary>
    public static DateTime? LerData(string? t) => DateTime.TryParseExact(t?.Trim(), "dd/MM/yyyy", Br, System.Globalization.DateTimeStyles.None, out var d) ? d : null;
    /// <summary>Competência digitada mm/aaaa (primeiro dia do mês); null enquanto incompleta ou inválida.</summary>
    public static DateTime? LerMes(string? t) => DateTime.TryParseExact(t?.Trim(), "MM/yyyy", Br, System.Globalization.DateTimeStyles.None, out var d) && d.Year >= 1900 ? d : null;
}

public sealed record Opcao<T>(T Valor, string Texto)
{
    public override string ToString() => Texto;
}

/// <summary>Lista de clientes (e/ou fornecedores) do cadastro próprio do escritório para as caixas de escolha das telas.</summary>
internal static class ListaPessoas
{
    public static async Task Preencher(ObservableCollection<Opcao<long?>> destino, VorticisApp app, long escritorio, long usuario, string vazio,
                                       Func<PessoaEscritorio, bool>? filtro = null)
    {
        var pessoas = await app.Escritorio().ListarPessoasAsync(escritorio, usuario);
        destino.Clear();
        destino.Add(new Opcao<long?>(null, vazio));
        foreach (var p in pessoas.Where(p => p.Ativo && (filtro ?? (x => x.Cliente))(p))) destino.Add(new Opcao<long?>(p.Id, $"{p.Codigo} – {p.Nome}"));
    }
}

// ---------------------------------------------------------------------------------------------- clientes e fornecedores do escritório

public sealed record PessoaLinha(PessoaEscritorio P)
{
    public int Codigo => P.Codigo;
    /// <summary>Código com 4 dígitos (o escritório é o 0001), como o código das empresas.</summary>
    public string CodigoTexto => P.Codigo.ToString("0000");
    public string Nome => P.Nome;
    public string Documento => P.DocumentoFormatado;
    public string Papel => P.Papel;
    public string Contato => string.Join(" · ", new[] { P.Contato, P.Telefone, P.Email }.Where(x => !string.IsNullOrWhiteSpace(x)));
    public string Situacao => P.Ativo ? "Ativo" : "Inativo";
    public string Fantasia => P.NomeFantasia ?? "";
    public string Regime => P.Regime ?? "";
    public string Cidade => P.Municipio is { Length: > 0 } m ? (P.Uf is { Length: > 0 } uf ? $"{m}/{uf}" : m) : "";
    public string Modulos => P.Modulos == Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum ? "" : Vorticis.Application.Cadastros.ModulosEmpresaExtensoes.Nome(P.Modulos);
}

/// <summary>
/// Cadastro próprio do Escritório (Cadastros › Clientes); a marca de fornecedor de cadastros antigos é preservada ao gravar.
/// O cliente tem os dados do cadastro de empresas (importados pela consulta do CNPJ), os módulos do contrato (com algum marcado, a
/// empresa é cadastrada nos demais módulos) e o honorário, na aba Contrato.
/// </summary>
public abstract partial class PessoasViewModel(IContexto contexto, bool clientes) : CadastroViewModel(contexto)
{
    public ObservableCollection<PessoaLinha> Lista { get; } = [];
    private IReadOnlyList<PessoaEscritorio> _todos = [];

    public bool ModoClientes => clientes;
    public string Titulo => clientes ? "Clientes do escritório" : "Fornecedores do escritório";
    public string TextoOutroPapel => clientes ? "Também é fornecedor do escritório" : "Também é cliente do escritório";
    public static IReadOnlyList<string> Regimes { get; } = RegrasEscritorio.Regimes.Select(r => r.Rotulo).ToList();

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemSelecionado))] private PessoaLinha? _selecionado;
    [ObservableProperty] private string _filtro = "";
    [ObservableProperty] private string _codigo = "";
    [ObservableProperty] private string _nome = "";
    [ObservableProperty] private string _documento = "";
    [ObservableProperty] private bool _outroPapel;
    [ObservableProperty] private string _regime = "";
    [ObservableProperty] private string _contato = "";
    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _telefone = "";
    [ObservableProperty] private string _endereco = "";
    [ObservableProperty] private string _municipio = "";
    [ObservableProperty] private string _uf = "";
    [ObservableProperty] private bool _ativo = true;
    [ObservableProperty] private string _observacao = "";
    // dados de empresa do cliente (como no cadastro de empresas)
    [ObservableProperty] private string _nomeFantasia = "";
    [ObservableProperty] private string _naturezaJuridica = "";
    [ObservableProperty] private string _cnae = "";
    [ObservableProperty] private string _inscricaoEstadual = "";
    [ObservableProperty] private DateTime? _inicioAtividades;
    [ObservableProperty] private string _cep = "";
    [ObservableProperty] private string _logradouro = "";
    [ObservableProperty] private string _numero = "";
    [ObservableProperty] private string _complemento = "";
    [ObservableProperty] private string _bairro = "";
    [ObservableProperty] private string _codMunicipioIbge = "";
    [ObservableProperty] private string _origemDados = "";
    // módulos do contrato
    [ObservableProperty] private bool _modContabil;
    [ObservableProperty] private bool _modFiscal;
    [ObservableProperty] private bool _modFolha;
    [ObservableProperty] private bool _modCondominio;
    [ObservableProperty] private bool _modGerencial;
    [ObservableProperty] private bool _modFrota;
    [ObservableProperty] private string _situacaoModulos = "";

    public bool TemSelecionado => Selecionado is not null;
    public override bool PodeManter => Contexto.Pode(Permissao.EscritorioTarefas);
    protected override string NomeRegistro => clientes ? "cliente" : "fornecedor";
    protected override string? DescricaoSelecionado => Selecionado is { } s ? $"{s.Codigo} – {s.Nome}" : null;

    public virtual void AtualizarPermissoes() => AtualizarBarra();

    public async Task CarregarAsync()
    {
        if (Contexto.App is not { } app || Contexto.EmpresaId is not { } empresa || Contexto.Sessao is not { } sessao) return;
        var g = NovaGeracao();
        var lista = await app.Escritorio().ListarPessoasAsync(empresa, sessao.Id);
        if (!EhAtual(g)) return;
        _todos = lista;
        Filtrar();
        if (Contexto.ClienteEmFocoId is { } foco && Lista.FirstOrDefault(l => l.P.Id == foco) is { } emFoco) Selecionado = emFoco;   // cliente em foco na barra
    }

    private bool DoPapel(PessoaEscritorio p) => clientes ? p.Cliente : p.Fornecedor;

    partial void OnFiltroChanged(string value) => Filtrar();

    private void Filtrar()
    {
        var id = Selecionado?.P.Id;
        var f = Filtro.Trim();
        Lista.Clear();
        foreach (var p in _todos.Where(p => DoPapel(p) && (f.Length == 0 || p.Nome.Contains(f, StringComparison.CurrentCultureIgnoreCase) || p.Codigo.ToString() == f
                                                         || (p.Documento ?? "").Contains(f))))
            Lista.Add(new PessoaLinha(p));
        Selecionado = Lista.FirstOrDefault(l => l.P.Id == id);
    }

    partial void OnSelecionadoChanged(PessoaLinha? value)
    {
        if (EmConsulta) MostrarSelecionado();
        AtualizarBarra();
        _ = AoSelecionarAsync(value?.P);
    }

    protected virtual Task AoSelecionarAsync(PessoaEscritorio? p) => Task.CompletedTask;

    /// <summary>Depois de gravar o cadastro (antes de recarregar a lista): grava o que a ficha tem além do cadastro (o honorário do contrato).</summary>
    protected virtual Task AposGravarAsync(VorticisApp app, long escritorio, long pessoa, long usuario) => Task.CompletedTask;

    /// <summary>Logo da empresa vinculada ao cliente (cadastro único de empresas, usado no cabeçalho dos relatórios).</summary>
    public Vorticis.Desktop.Comum.ViewModels.LogoEmpresaEditor Logo { get; } = new();

    protected async Task CarregarLogoAsync(long? empresaVinculada)
    {
        Vorticis.Application.Cadastros.LogoEmpresa? logo = null;
        if (empresaVinculada is { } id && Contexto.App is { } app) logo = await app.Empresas.ObterLogoAsync(id);
        Logo.Carregar(logo);
    }

    protected override void MostrarSelecionado()
    {
        var p = Selecionado?.P;
        (Codigo, Nome, Documento) = (p?.Codigo.ToString() ?? "", p?.Nome ?? "", p?.DocumentoFormatado ?? "");
        OutroPapel = p is not null && (clientes ? p.Fornecedor : p.Cliente);
        (Regime, Contato, Email, Telefone) = (p?.Regime ?? "", p?.Contato ?? "", p?.Email ?? "", p?.Telefone ?? "");
        (Endereco, Municipio, Uf, Ativo, Observacao) = (p?.Endereco ?? "", p?.Municipio ?? "", p?.Uf ?? "", p?.Ativo ?? true, p?.Observacao ?? "");
        (NomeFantasia, NaturezaJuridica, Cnae, InscricaoEstadual) = (p?.NomeFantasia ?? "", p?.NaturezaJuridica ?? "", p?.Cnae ?? "", p?.InscricaoEstadual ?? "");
        InicioAtividades = p?.InicioAtividades is { } d ? Ext.Dt(d) : null;
        (Cep, Logradouro, Numero, Complemento, Bairro, CodMunicipioIbge) =
            (p?.Cep ?? "", p?.Logradouro ?? "", p?.Numero ?? "", p?.Complemento ?? "", p?.Bairro ?? "", p?.CodMunicipioIbge ?? "");
        var m = p?.Modulos ?? Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum;
        (ModContabil, ModFiscal, ModFolha) = (m.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Contabil), m.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Fiscal),
                                              m.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Folha));
        (ModCondominio, ModGerencial, ModFrota) = (m.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Condominio),
                                                   m.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Erp),
                                                   m.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Frota));
        SituacaoModulos = p?.EmpresaVinculadaId is null
            ? "Marque os módulos do contrato: ao gravar, o cliente é cadastrado como empresa nesses módulos, com o mesmo código em todos eles (só o administrador)."
            : $"Cliente já cadastrado como empresa nos módulos marcados (código {p.EmpresaVinculadaId:0000}, o mesmo em todos os módulos). Marque outros para incluí-lo neles também.";
        OrigemDados = "";
    }

    private Vorticis.Application.Cadastros.ModulosEmpresa ModulosMarcados()
    {
        var m = Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum;
        if (ModContabil) m |= Vorticis.Application.Cadastros.ModulosEmpresa.Contabil;
        if (ModFiscal) m |= Vorticis.Application.Cadastros.ModulosEmpresa.Fiscal;
        if (ModFolha) m |= Vorticis.Application.Cadastros.ModulosEmpresa.Folha;
        if (ModCondominio) m |= Vorticis.Application.Cadastros.ModulosEmpresa.Condominio;
        if (ModGerencial) m |= Vorticis.Application.Cadastros.ModulosEmpresa.Erp;
        if (ModFrota) m |= Vorticis.Application.Cadastros.ModulosEmpresa.Frota;
        return m;
    }

    protected override void PrepararInclusao()
    {
        Selecionado = null;
        Logo.Carregar(null);
        MostrarSelecionado();
        Codigo = Sequencia.MenorLivre(_todos.Select(p => p.Codigo)).ToString();
    }

    /// <summary>Preenche o cliente com os dados da Receita Federal (base pública), como em Cadastros › Empresas.</summary>
    [RelayCommand]
    private Task BuscarCnpjAsync() => ExecutarAsync(async (app, _, _) =>
    {
        var r = await app.Empresas.ConsultarCnpjAsync(Documento);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        AplicarConsulta(r.Valor);
        Mensagem = $"Dados importados de {r.Valor.Fonte}. Confira antes de gravar.";
    });

    public void AplicarConsulta(Vorticis.Application.Cadastros.DadosCnpj d)
    {
        Nome = d.RazaoSocial;
        static string Ou(string? novo, string atual) => string.IsNullOrWhiteSpace(novo) ? atual : novo;
        NomeFantasia = Ou(d.NomeFantasia, NomeFantasia);
        NaturezaJuridica = Ou(d.NaturezaJuridica, NaturezaJuridica);
        Cnae = Ou(d.CnaePrincipal, Cnae);
        Uf = Ou(d.Uf, Uf);
        CodMunicipioIbge = Ou(d.CodMunicipioIbge, CodMunicipioIbge);
        Municipio = Ou(d.Municipio, Municipio);
        if (d.DataInicioAtividades is { } ini) InicioAtividades = Ext.Dt(ini);
        (Cep, Logradouro, Numero, Complemento, Bairro) = (Ou(d.Cep, Cep), Ou(d.Logradouro, Logradouro), Ou(d.Numero, Numero), Ou(d.Complemento, Complemento), Ou(d.Bairro, Bairro));
        (Email, Telefone) = (Ou(d.Email, Email), Ou(d.Telefone, Telefone));
        if (d.RegimeSugerido is { } reg) Regime = RegrasEscritorio.Regimes.First(x => x.Regime == reg).Rotulo;
        OrigemDados = $"Dados de {d.Fonte} em {d.ConsultadoEm.LocalDateTime:dd/MM/yyyy HH:mm}" + (d.Ativa ? "" : $" — situação cadastral: {d.SituacaoCadastral}");
    }

    protected override async Task<bool> GravarAsync(bool inclusao)
    {
        var ok = false;
        await ExecutarAsync(async (app, empresa, usuario) =>
        {
            if (!int.TryParse(Codigo.Trim(), out var cod)) { Erros.Add("Informe o código (número)."); return; }
            var anterior = inclusao ? null : Selecionado?.P;
            // Cliente novo nos módulos vira empresa compartilhada: exige confirmação antes de gravar.
            if (clientes && ModulosMarcados() != Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum && anterior?.EmpresaVinculadaId is null
                && !await Contexto.ConfirmarAsync("Cadastrar esta empresa em quais módulos?", Vorticis.Application.Cadastros.MensagensEmpresa.AvisoCompartilhado, "Continuar", "Cancelar"))
            { Erros.Add("Cadastro cancelado."); return; }
            var p = new PessoaEscritorio(anterior?.Id ?? 0, cod, clientes || OutroPapel, !clientes || OutroPapel, Nome, Documento, Regime, Contato, Email, Telefone, Endereco,
                                         Municipio, Uf, Ativo, Observacao, NomeFantasia, NaturezaJuridica, Cnae, InscricaoEstadual,
                                         InicioAtividades is { } ini ? DateOnly.FromDateTime(ini) : null, Cep, Logradouro, Numero, Complemento, Bairro, CodMunicipioIbge,
                                         anterior?.EmpresaVinculadaId,
                                         // os módulos só são marcados no cadastro de clientes; o de fornecedores não mexe na empresa vinculada
                                         clientes ? ModulosMarcados() : Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum);
            var r = await app.Escritorio().GravarPessoaAsync(empresa, p, usuario);
            if (!r.Sucesso) { MostrarResultado(r, ""); return; }
            ok = true;
            await AposGravarAsync(app, empresa, r.Valor, usuario);
            Modo = ModoCadastro.Consulta;
            await CarregarAsync();
            await Contexto.RecarregarClientesSeletorAsync();   // o seletor de clientes da barra mostra o cadastro atualizado
            Selecionado = Lista.FirstOrDefault(l => l.P.Id == r.Valor);
                        if (clientes && Logo.Alterado && Selecionado?.P.EmpresaVinculadaId is { } empId)
            {
                var salva = await app.Empresas.SalvarLogoAsync(empId, Logo.Logo);
                if (!salva.Sucesso) foreach (var e in salva.Erros) Erros.Add(e);
                else { Logo.Carregar(Logo.Logo); await Contexto.AtualizarLogoRelatoriosAsync(); }
            }
            else if (clientes && Logo.Alterado) Erros.Add("A logo só pode ser gravada depois que o cliente for cadastrado como empresa: marque ao menos um módulo e salve de novo.");
            Mensagem = (inclusao ? "Cadastro incluído." : "Cadastro alterado.")
                       + (p.Modulos != Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum ? " Empresa cadastrada/atualizada nos módulos marcados."
                          + (Selecionado?.P.EmpresaVinculadaId is { } eid ? " " + Vorticis.Application.Cadastros.MensagensEmpresa.CodigoUnico(eid) : "") : "");
        }, Permissao.EscritorioTarefas);
        return ok;
    }

    protected override async Task<bool> ExcluirSelecionadoAsync()
    {
        var ok = false;
        await ExecutarAsync(async (app, empresa, usuario) =>
        {
            if (Selecionado is null) return;
            var r = await app.Escritorio().ExcluirPessoaAsync(empresa, Selecionado.P.Id, usuario);
            if (!r.Sucesso) { MostrarResultado(r, ""); return; }
            ok = true;
            Selecionado = null;
            await CarregarAsync();
            await Contexto.RecarregarClientesSeletorAsync();
            Mensagem = "Cadastro excluído.";
        }, Permissao.EscritorioTarefas);
        return ok;
    }
}

/// <summary>
/// Cadastros › Clientes: dados cadastrais (como o cadastro de empresas) e a aba Contrato, com os módulos contratados e o honorário (valor,
/// dia do vencimento e periodicidade). As cobranças ficam em Financeiro › Honorários.
/// </summary>
public sealed partial class ClientesEscritorioViewModel(IContexto contexto) : PessoasViewModel(contexto, true)
{
    public static IReadOnlyList<Opcao<PeriodicidadeHonorario>> PeriodicidadesHonorario { get; } =
        [.. Enum.GetValues<PeriodicidadeHonorario>().Select(p => new Opcao<PeriodicidadeHonorario>(p, p.Rotulo()))];

    private ContratoHonorario? _honorario;
    [ObservableProperty] private string _valorHonorario = "";
    [ObservableProperty] private decimal? _diaHonorario = 10;
    [ObservableProperty] private Opcao<PeriodicidadeHonorario>? _periodicidadeHonorario = PeriodicidadesHonorario[0];
    [ObservableProperty] private string _situacaoHonorario = "";

    /// <summary>A tela mostra a lista de clientes; a ficha (dados e contrato) abre numa janela por cima.</summary>
    protected override bool FichaEmJanela => true;

    protected override void MostrarSelecionado()
    {
        base.MostrarSelecionado();
        MostrarHonorario();
    }

    private void MostrarHonorario()
    {
        var h = _honorario is { } x && x.PessoaId == Selecionado?.P.Id ? x : null;
        ValorHonorario = h is null ? "" : Formato.Moeda(h.Valor);
        DiaHonorario = h?.DiaVencimento ?? 10;
        PeriodicidadeHonorario = PeriodicidadesHonorario.First(p => p.Valor == (h?.Periodicidade ?? Escritorio.PeriodicidadeHonorario.Mensal));
        SituacaoHonorario = h is null ? "Sem honorário no contrato: informe o valor para as cobranças serem geradas em Financeiro › Honorários."
            : h.Periodicidade switch
            {
                Escritorio.PeriodicidadeHonorario.Mensal => $"Honorário de {Formato.Moeda(h.Valor)} por mês, vencimento no dia {h.DiaVencimento}.",
                Escritorio.PeriodicidadeHonorario.Anual => $"Honorário de {Formato.Moeda(h.Valor)} por ano, cobrado em {h.Inicio:MM} de cada ano, vencimento no dia {h.DiaVencimento}.",
                _ => $"Honorário especial de {Formato.Moeda(h.Valor)}: as cobranças são lançadas em Financeiro › Honorários (Novo honorário).",
            };
    }

    protected override async Task AoSelecionarAsync(PessoaEscritorio? p)
    {
        await CarregarLogoAsync(p?.EmpresaVinculadaId);
        _honorario = p is not null && Contexto.App is { } app && Contexto.Sessao is { } sessao && Contexto.EmpresaId is { } empresa
            ? (await app.Escritorio().ListarHonorariosAsync(empresa, sessao.Id)).FirstOrDefault(h => h.PessoaId == p.Id)
            : null;
        if (EmConsulta) MostrarHonorario();
    }

    protected override async Task AposGravarAsync(VorticisApp app, long escritorio, long pessoa, long usuario)
    {
        var valor = Formato.LerValor(ValorHonorario) ?? 0;
        var anterior = _honorario?.PessoaId == pessoa ? _honorario : null;
        Resultado r;
        if (valor > 0)
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            r = await app.Escritorio().GravarHonorarioAsync(escritorio, new ContratoHonorario(anterior?.Id ?? 0, pessoa, valor, (int)(DiaHonorario ?? 10),
                anterior?.Inicio ?? new DateOnly(hoje.Year, hoje.Month, 1), anterior?.Fim, anterior?.IndiceReajuste ?? "NENHUM", anterior?.Observacao, null,
                PeriodicidadeHonorario?.Valor ?? Escritorio.PeriodicidadeHonorario.Mensal), usuario);
        }
        else if (anterior is not null) r = await app.Escritorio().ExcluirHonorarioAsync(escritorio, pessoa, usuario);
        else return;
        if (!r.Sucesso) foreach (var e in r.Erros) Erros.Add("Honorário: " + e);
        _honorario = (await app.Escritorio().ListarHonorariosAsync(escritorio, usuario)).FirstOrDefault(h => h.PessoaId == pessoa);
    }
}

// ---------------------------------------------------------------------------------------------- carteira

/// <summary>Quadro de resumo exibido no topo dos relatórios e da carteira do Escritório.</summary>
public sealed record IndicadorRelatorio(string Rotulo, string Valor, string Detalhe = "", bool Destaque = false);

public sealed record ClienteLinha(ClienteEscritorio C)
{
    public int Codigo => C.Codigo;
    public string CodigoTexto => C.Codigo.ToString("0000");
    public string Nome => C.Nome;
    public string Documento => C.Documento switch
    {
        { Length: 14 } d => Vorticis.Domain.Cadastros.Cnpj.Formatar(d),
        { Length: 11 } d => Vorticis.Domain.Cadastros.Cpf.Formatar(d),
        _ => "",
    };
    public string Regime => C.Regime ?? "";
    public string Tarefas => C.TarefasAtrasadas > 0 ? $"{C.TarefasPendentes} ({C.TarefasAtrasadas} atrasada(s))" : C.TarefasPendentes.ToString();
    public string Honorario => C.HonorarioMensal == 0 ? "" : Formato.Moeda(C.HonorarioMensal);
    public string EmAberto => C.HonorariosEmAberto == 0 ? "" : Formato.Moeda(C.HonorariosEmAberto);
    public string Contato => C.Contato ?? "";
}

/// <summary>Escritório › Carteira de clientes: clientes do cadastro próprio do escritório, com tarefas e honorários.</summary>
public partial class CarteiraViewModel(IContexto contexto) : ModuloViewModel(contexto)
{
    public ObservableCollection<ClienteLinha> Lista { get; } = [];
    public ObservableCollection<IndicadorRelatorio> Indicadores { get; } = [];
    [ObservableProperty] private string _totais = "";

    public async Task CarregarAsync()
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        var g = NovaGeracao();
        var itens = await app.Escritorio().CarteiraAsync(empresa, sessao.Id, DateOnly.FromDateTime(DateTime.Today));
        if (!EhAtual(g)) return;
        if (Contexto.ClienteEmFocoId is { } foco) itens = itens.Where(c => c.PessoaId == foco).ToList();   // cliente em foco na barra
        Lista.Clear();
        foreach (var c in itens) Lista.Add(new ClienteLinha(c));
        var mensal = itens.Sum(c => c.HonorarioMensal);
        var aberto = itens.Sum(c => c.HonorariosEmAberto);
        var pendentes = itens.Sum(c => c.TarefasPendentes);
        var atrasadas = itens.Sum(c => c.TarefasAtrasadas);
        Indicadores.Clear();
        Indicadores.Add(new("Clientes ativos", itens.Count.ToString(), Contexto.ClienteEmFocoId is not null ? "Cliente selecionado no topo" : "Carteira ativa do escritório"));
        Indicadores.Add(new("Honorários mensais", $"R$ {Formato.Moeda(mensal)}", $"{itens.Count(c => c.HonorarioMensal > 0)} com contrato vigente"));
        Indicadores.Add(new("Em aberto", $"R$ {Formato.Moeda(aberto)}", $"{itens.Count(c => c.HonorariosEmAberto > 0)} cliente(s) com saldo", aberto > 0));
        Indicadores.Add(new("Tarefas abertas", pendentes.ToString(), atrasadas > 0 ? $"{atrasadas} atrasada(s)" : "Nenhuma atrasada", atrasadas > 0));
        Totais = $"{itens.Count} cliente(s) · honorários mensais {Formato.Moeda(mensal)} · em aberto {Formato.Moeda(aberto)} · "
                 + $"{atrasadas} tarefa(s) atrasada(s)";
    }

    [RelayCommand]
    private Task AtualizarAsync() => CarregarAsync();
}

// ---------------------------------------------------------------------------------------------- tarefas

public sealed record TarefaLinha(Tarefa T)
{
    public string Vencimento => T.Vencimento.ToString("dd/MM/yyyy");
    public string Cliente => T.PessoaNome ?? "(escritório)";
    public string Titulo => T.Titulo;
    public string Responsavel => T.ResponsavelNome ?? "";
    public string Prioridade => T.Prioridade switch { 1 => "Alta", 3 => "Baixa", _ => "Normal" };
    public string Situacao => T.Atrasada(DateOnly.FromDateTime(DateTime.Today)) ? "ATRASADA" : T.Situacao.Rotulo();
    public string Repete => T.Recorrencia.Rotulo();
}

/// <summary>Escritório › Tarefas e prazos: tarefas do escritório (de um cliente ou internas), com responsável, prioridade e recorrência.</summary>
public partial class TarefasViewModel(IContexto contexto) : ModuloViewModel(contexto), IComFicha
{
    /// <summary>A tela mostra a lista de tarefas; a ficha da tarefa abre em janela (Nova tarefa, Abrir, duplo clique ou Enter).</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TituloFicha))] private bool _fichaAberta;

    public string TituloFicha => Selecionada is { } t ? $"Tarefa: {t.Titulo}" : "Nova tarefa";

    /// <summary>A ficha é de uma tarefa já gravada (mostra Concluir e Excluir).</summary>
    public bool TarefaGravada => Selecionada is not null;

    [RelayCommand]
    private void Abrir()
    {
        if (Selecionada is null) { Erros.Add("Selecione a tarefa na lista."); return; }
        (Mensagem, FichaAberta) = (null, true);
        Erros.Clear();
    }

    /// <summary>Fechar sem gravar: a ficha volta ao que está gravado.</summary>
    [RelayCommand]
    public void FecharFicha()
    {
        FichaAberta = false;
        Mostrar(Selecionada);
    }

    public ObservableCollection<TarefaLinha> Lista { get; } = [];
    public ObservableCollection<Opcao<long?>> Responsaveis { get; } = [];
    public ObservableCollection<Opcao<long?>> Clientes { get; } = [];
    public ObservableCollection<Opcao<long?>> FiltroClientes { get; } = [];
    public static IReadOnlyList<Opcao<int>> Prioridades { get; } = [new(1, "Alta"), new(2, "Normal"), new(3, "Baixa")];
    public static IReadOnlyList<Opcao<SituacaoTarefa>> Situacoes { get; } =
        [.. Enum.GetValues<SituacaoTarefa>().Select(s => new Opcao<SituacaoTarefa>(s, s.Rotulo()))];
    public static IReadOnlyList<Opcao<Recorrencia>> Recorrencias { get; } =
        [.. Enum.GetValues<Recorrencia>().Select(r => new Opcao<Recorrencia>(r, r.Rotulo()))];

    [ObservableProperty] private Opcao<long?>? _filtroCliente;
    private long? _foco;
    [ObservableProperty] private bool _somenteAbertas = true;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TituloFicha), nameof(TarefaGravada))] private TarefaLinha? _selecionada;
    [ObservableProperty] private Opcao<long?>? _cliente;
    [ObservableProperty] private string _titulo = "";
    [ObservableProperty] private string _descricao = "";
    [ObservableProperty] private DateTime? _vencimento = DateTime.Today;
    [ObservableProperty] private Opcao<long?>? _responsavel;
    [ObservableProperty] private Opcao<int>? _prioridade = Prioridades[1];
    [ObservableProperty] private Opcao<SituacaoTarefa>? _situacao = Situacoes[0];
    [ObservableProperty] private Opcao<Recorrencia>? _recorrencia = Recorrencias[0];
    [ObservableProperty] private string _kpiAbertas = "0";
    [ObservableProperty] private string _kpiAtrasadas = "0";
    [ObservableProperty] private string _kpiSemana = "0";
    [ObservableProperty] private string _kpiConcluidas = "0";
    private bool _carregando;

    public bool PodeEditar => Contexto.Pode(Permissao.EscritorioTarefas);
    public void AtualizarPermissoes() => OnPropertyChanged(nameof(PodeEditar));

    partial void OnFiltroClienteChanged(Opcao<long?>? value) { if (!_carregando) Disparar(CarregarAsync); }
    partial void OnSomenteAbertasChanged(bool value) => Disparar(CarregarAsync);
    partial void OnSelecionadaChanged(TarefaLinha? value) => Mostrar(value);

    private void Mostrar(TarefaLinha? value)
    {
        if (value?.T is not { } t) return;
        (Titulo, Descricao, Vencimento) = (t.Titulo, t.Descricao ?? "", Ext.Dt(t.Vencimento));
        Cliente = Clientes.FirstOrDefault(c => c.Valor == t.PessoaId) ?? Clientes.FirstOrDefault();
        Responsavel = Responsaveis.FirstOrDefault(r => r.Valor == t.ResponsavelId) ?? Responsaveis.FirstOrDefault();
        Prioridade = Prioridades.First(p => p.Valor == t.Prioridade);
        Situacao = Situacoes.First(s => s.Valor == t.Situacao);
        Recorrencia = Recorrencias.First(r => r.Valor == t.Recorrencia);
    }

    public async Task CarregarAsync()
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        var g = NovaGeracao();
        // a tela é sempre do cliente escolhido no topo (Cliente:): não mistura clientes
        var filtro = _foco = Contexto.ClienteEmFocoId ?? FiltroCliente?.Valor;
        var itens = await app.Escritorio().ListarTarefasAsync(empresa, filtro, SomenteAbertas, sessao.Id);
        var usuarios = await app.Escritorio().ListarUsuariosAsync();
        if (!EhAtual(g)) return;
        _carregando = true;
        try
        {
            var clienteAtual = Cliente?.Valor;
            await ListaPessoas.Preencher(Clientes, app, empresa, sessao.Id, "(tarefa interna do escritório)");
            await ListaPessoas.Preencher(FiltroClientes, app, empresa, sessao.Id, "(escolha o cliente no topo)");
            Cliente = Clientes.FirstOrDefault(c => c.Valor == clienteAtual) ?? Clientes[0];
            FiltroCliente = FiltroClientes.FirstOrDefault(c => c.Valor == filtro) ?? FiltroClientes[0];
        }
        finally { _carregando = false; }
        if (Responsaveis.Count != usuarios.Count + 1)
        {
            Responsaveis.Clear();
            Responsaveis.Add(new Opcao<long?>(null, "(ninguém)"));
            foreach (var (id, nome) in usuarios) Responsaveis.Add(new Opcao<long?>(id, nome));
        }
        Responsavel ??= Responsaveis.FirstOrDefault(r => r.Valor == sessao.Id) ?? Responsaveis[0];
        Lista.Clear();
        foreach (var t in itens) Lista.Add(new TarefaLinha(t));
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var em7 = hoje.AddDays(7);
        var abertas = itens.Where(t => t.Situacao != SituacaoTarefa.Concluida && t.Situacao != SituacaoTarefa.Cancelada).ToList();
        KpiAbertas = abertas.Count.ToString();
        KpiAtrasadas = abertas.Count(t => t.Vencimento < hoje).ToString();
        KpiSemana = abertas.Count(t => t.Vencimento >= hoje && t.Vencimento <= em7).ToString();
        KpiConcluidas = itens.Count(t => t.Situacao == SituacaoTarefa.Concluida).ToString();
    }

    [RelayCommand]
    private void Nova()
    {
        Selecionada = null;
        (Titulo, Descricao, Vencimento) = ("", "", DateTime.Today);
        (Prioridade, Situacao, Recorrencia) = (Prioridades[1], Situacoes[0], Recorrencias[0]);
        Cliente = Clientes.FirstOrDefault(c => c.Valor == FiltroCliente?.Valor) ?? Clientes.FirstOrDefault();
        Responsavel = Responsaveis.FirstOrDefault(r => r.Valor == Contexto.Sessao?.Id) ?? Responsaveis.FirstOrDefault();
        Mensagem = "Preencha a tarefa e clique em Gravar.";
        Erros.Clear();
        FichaAberta = true;
    }

    [RelayCommand]
    private Task GravarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var t = new Tarefa(Selecionada?.T.Id ?? 0, empresa, Cliente?.Valor, Titulo, string.IsNullOrWhiteSpace(Descricao) ? null : Descricao,
                           Ext.Dia(Vencimento), Responsavel?.Valor, Prioridade?.Valor ?? 2, Situacao?.Valor ?? SituacaoTarefa.Pendente, Recorrencia?.Valor ?? Escritorio.Recorrencia.Nenhuma);
        var r = await app.Escritorio().GravarTarefaAsync(t, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        FichaAberta = false;
        await CarregarAsync();
        Selecionada = Lista.FirstOrDefault(l => l.T.Id == r.Valor);
        Mensagem = "Tarefa gravada.";
    }, Permissao.EscritorioTarefas);

    /// <summary>Cria as tarefas do mês de trabalho a partir do calendário de obrigações da empresa do cliente em foco.</summary>
    [RelayCommand]
    private Task GerarObrigacoesAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Contexto.ClienteEmFocoId is not { } pessoaId || Contexto.Sessao is not { } sessao) { Erros.Add("Escolha o cliente no topo da tela."); return; }
        var pessoa = (await app.Escritorio().ListarPessoasAsync(empresa, usuario)).FirstOrDefault(p => p.Id == pessoaId);
        if (pessoa?.EmpresaVinculadaId is not { } vinculada)
        {
            Erros.Add("O cliente ainda não tem módulos contratados (aba Contrato do cadastro): sem isso, o sistema não sabe as obrigações dele.");
            return;
        }
        var mes = new DateOnly(Contexto.PeriodoTrabalho.Year, Contexto.PeriodoTrabalho.Month, 1);
        var obr = await app.Obrigacoes.ListarAsync(usuario, vinculada, mes, mes.AddMonths(1).AddDays(-1), DateOnly.FromDateTime(DateTime.Today));
        if (!obr.Sucesso) { MostrarResultado(obr, ""); return; }
        var r = await app.Escritorio().GerarTarefasDeObrigacoesAsync(empresa, pessoaId, obr.Valor, Responsavel?.Valor ?? sessao.Id, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await CarregarAsync();
        Mensagem = r.Valor == 0
            ? $"Nenhuma tarefa nova: as obrigações de {mes:MM/yyyy} de {pessoa.Nome} já estão na lista ou foram cumpridas."
            : $"{r.Valor} tarefa(s) criada(s) com as obrigações que vencem em {mes:MM/yyyy}.";
    }, Permissao.EscritorioTarefas);

    [RelayCommand]
    private Task ConcluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Selecionada?.T is not { } t) { Erros.Add("Selecione a tarefa na lista."); return; }
        var r = await app.Escritorio().ConcluirTarefaAsync(t, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        FichaAberta = false;
        await CarregarAsync();
        Mensagem = r.Valor is null ? "Tarefa concluída." : "Tarefa concluída; a próxima ocorrência foi criada.";
    }, Permissao.EscritorioTarefas);

    [RelayCommand]
    private Task ExcluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Selecionada?.T is not { } t) { Erros.Add("Selecione a tarefa na lista."); return; }
        if (!await Contexto.ConfirmarAsync("Excluir tarefa", $"Excluir a tarefa \"{t.Titulo}\"?")) return;
        var r = await app.Escritorio().ExcluirTarefaAsync(empresa, t.Id, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        FichaAberta = false;
        Selecionada = null;
        await CarregarAsync();
        Mensagem = "Tarefa excluída.";
    }, Permissao.EscritorioTarefas);
}

// ---------------------------------------------------------------------------------------------- protocolos

public sealed record ProtocoloLinha(Protocolo P)
{
    public int Numero => P.Numero;
    public string Data => P.Data.ToString("dd/MM/yyyy");
    public string Cliente => P.ClienteNome ?? "";
    public string Tipo => P.Tipo == TipoProtocolo.Entrega ? "Entrega ao cliente" : "Recebido do cliente";
    public string Documento => P.Documento;
    public string Pessoa => P.Pessoa;
    public string Usuario => P.UsuarioNome ?? "";
}

/// <summary>Escritório › Protocolo de documentos: entregas e recebimentos de documentos dos clientes do escritório, numerados.</summary>
public partial class ProtocolosViewModel(IContexto contexto) : ModuloViewModel(contexto), IComFicha
{
    /// <summary>A tela mostra os protocolos registrados; Registrar protocolo abre a ficha em janela.</summary>
    [ObservableProperty] private bool _fichaAberta;

    public string TituloFicha => "Registrar protocolo";

    [RelayCommand]
    private void Novo()
    {
        (Documento, Descricao, Pessoa, Data, Tipo) = ("", "", "", DateTime.Today, Tipos[0]);
        Erros.Clear();
        Mensagem = null;
        FichaAberta = true;
    }

    [RelayCommand]
    public void FecharFicha() => FichaAberta = false;

    public ObservableCollection<ProtocoloLinha> Lista { get; } = [];
    public ObservableCollection<Opcao<long?>> Clientes { get; } = [];
    public static IReadOnlyList<Opcao<TipoProtocolo>> Tipos { get; } = [new(TipoProtocolo.Entrega, "Entrega ao cliente"), new(TipoProtocolo.Recebimento, "Recebido do cliente")];

    [ObservableProperty] private ProtocoloLinha? _selecionado;
    [ObservableProperty] private Opcao<long?>? _cliente;
    [ObservableProperty] private DateTime? _data = DateTime.Today;
    [ObservableProperty] private Opcao<TipoProtocolo>? _tipo = Tipos[0];
    [ObservableProperty] private string _documento = "";
    [ObservableProperty] private string _descricao = "";
    [ObservableProperty] private string _pessoa = "";

    public bool PodeEditar => Contexto.Pode(Permissao.EscritorioTarefas);
    public void AtualizarPermissoes() => OnPropertyChanged(nameof(PodeEditar));

    public async Task CarregarAsync()
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        var g = NovaGeracao();
        var itens = await app.Escritorio().ListarProtocolosAsync(empresa, sessao.Id);
        if (!EhAtual(g)) return;
        if (Contexto.ClienteEmFocoId is { } foco) itens = itens.Where(p => p.PessoaId == foco).ToList();   // cliente em foco na barra
        var atual = Contexto.ClienteEmFocoId ?? Cliente?.Valor;   // o protocolo é sempre do cliente escolhido no topo
        await ListaPessoas.Preencher(Clientes, app, empresa, sessao.Id, "(escolha o cliente)");
        Cliente = Clientes.FirstOrDefault(c => c.Valor == atual) ?? Clientes[0];
        Lista.Clear();
        foreach (var p in itens) Lista.Add(new ProtocoloLinha(p));
    }

    [RelayCommand]
    private Task IncluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Cliente?.Valor is not { } pessoa) { Erros.Add("Escolha o cliente."); return; }
        var r = await app.Escritorio().IncluirProtocoloAsync(new Protocolo(0, empresa, pessoa, 0, Ext.Dia(Data), Tipo?.Valor ?? TipoProtocolo.Entrega, Documento,
                                                                           string.IsNullOrWhiteSpace(Descricao) ? null : Descricao, Pessoa), usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        (Documento, Descricao, Pessoa) = ("", "", "");
        FichaAberta = false;
        await CarregarAsync();
        Mensagem = $"Protocolo nº {r.Valor} registrado.";
    }, Permissao.EscritorioTarefas);

    [RelayCommand]
    private Task ExcluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Selecionado?.P is not { } p) { Erros.Add("Selecione o protocolo na lista."); return; }
        if (!await Contexto.ConfirmarAsync("Excluir protocolo", $"Excluir o protocolo nº {p.Numero}?")) return;
        var r = await app.Escritorio().ExcluirProtocoloAsync(empresa, p.Id, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await CarregarAsync();
        Mensagem = "Protocolo excluído.";
    }, Permissao.EscritorioTarefas);
}

// ---------------------------------------------------------------------------------------------- honorários

public sealed partial class CobrancaLinha(CobrancaHonorario c, Action? aoMarcar = null) : ObservableObject
{
    public CobrancaHonorario C { get; } = c;
    [ObservableProperty] private bool _marcada;
    partial void OnMarcadaChanged(bool value) => aoMarcar?.Invoke();

    public string Cliente => C.PessoaNome ?? "";
    public string Tipo => C.Tipo.Rotulo();
    public string Descricao => C.Descricao ?? (C.Tipo == TipoCobranca.Honorario ? "Honorários" : "");
    public string Parcela => C.ParcelaTexto;
    public string Competencia => C.Competencia.ToString("MM/yyyy");
    public string Vencimento => C.Vencimento.ToString("dd/MM/yyyy");
    public string Valor => Formato.Moeda(C.Valor);
    public string Situacao => C.Vencida(DateOnly.FromDateTime(DateTime.Today)) ? "VENCIDA" : C.Situacao.Rotulo();
    public string Recebido
    {
        get
        {
            if (C.RecebidoEm is not { } d) return "";
            var detalhes = string.Join(" · ", new[]
            {
                C.Juros > 0 ? $"juros {Formato.Moeda(C.Juros)}" : null,
                C.Multa > 0 ? $"multa {Formato.Moeda(C.Multa)}" : null,
                C.ObservacaoBaixa,
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
            return $"{d:dd/MM/yyyy} – {Formato.Moeda(C.ValorRecebido ?? 0)}{(detalhes.Length > 0 ? $" ({detalhes})" : "")}";
        }
    }
}

/// <summary>Parcela na prévia do lançamento (Financeiro › Honorários › Novo honorário / Cobrança avulsa).</summary>
public sealed record PreviaParcela(string Parcela, string Competencia, string Vencimento, string Valor);

public enum FiltroSituacaoCobranca { Todas, EmAberto, Vencidas, Recebidas, Canceladas }

/// <summary>
/// Financeiro › Honorários: as cobranças de honorários e avulsas de todos os clientes (ou do escolhido no topo), por competência.
/// Pesquisa pelo vencimento (de/até) e Carregar; Novo honorário (com parcelas: competência, valor, dia do vencimento e frequência), Cobrança
/// avulsa, Alterar, Baixar (uma ou várias selecionadas, com juros e multa opcionais), Estornar baixa, Cancelar e Excluir (uma ou várias marcadas).
/// As parcelas dos contratos vêm do Gerador de contratos (Gerar parcelas do contrato).
/// </summary>
public partial class HonorariosViewModel : ModuloViewModel
{
    public static IReadOnlyList<string> Indices { get; } = ["IPCA", "IGP-M", "INPC", "Salário mínimo", "Outro"];
    [ObservableProperty] private string _percentualReajuste = "";
    [ObservableProperty] private string _indiceReajuste = "IPCA";
    [ObservableProperty] private DateTime? _reajusteAPartirDe = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

    /// <summary>Reajuste anual do cliente em foco: honorário, contratos ativos e cobranças de honorário em aberto a partir da data.</summary>
    [RelayCommand]
    private Task ReajustarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Contexto.ClienteEmFocoId is not { } pessoa) { Erros.Add("Escolha o cliente no topo da tela (Cliente:)."); return; }
        if (Numeros.LerValor(PercentualReajuste) is not { } pct || pct == 0) { Erros.Add("Informe o percentual do reajuste (acumulado do índice em 12 meses)."); return; }
        var data = Ext.Dia(ReajusteAPartirDe);
        if (!await Contexto.ConfirmarAsync("Reajustar honorários",
                $"Reajustar em {Vorticis.Domain.Comum.Formato.Num(pct)}% ({IndiceReajuste}) o honorário de {Contexto.ClienteEmFocoNome} e as cobranças de honorário em aberto com vencimento a partir de {data:dd/MM/yyyy}?"))
            return;
        var r = await app.Escritorio().ReajustarHonorariosAsync(empresa, pessoa, pct, data, IndiceReajuste, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await CarregarAsync();
        PercentualReajuste = "";
        Mensagem = (r.Valor.NovoValor is { } v ? $"Honorário reajustado para {Vorticis.Domain.Comum.Formato.Moeda(v)}. " : "O cliente não tem honorário na aba Contrato. ")
                   + $"{r.Valor.Cobrancas} cobrança(s) em aberto atualizada(s).";
    }, Permissao.EscritorioHonorarios);

    public HonorariosViewModel(IContexto contexto) : base(contexto)
    {
        Lancamento = new LancamentoCobrancaViewModel(contexto, this);
        Baixa = new BaixaCobrancaViewModel(contexto, this);
        Renegociacao = new RenegociacaoCobrancaViewModel(contexto, this);
    }

    public LancamentoCobrancaViewModel Lancamento { get; }
    public BaixaCobrancaViewModel Baixa { get; }
    public RenegociacaoCobrancaViewModel Renegociacao { get; }
    public ObservableCollection<CobrancaLinha> Cobrancas { get; } = [];
    public static IReadOnlyList<Opcao<FiltroSituacaoCobranca>> Situacoes { get; } =
    [
        new(FiltroSituacaoCobranca.Todas, "Todas"), new(FiltroSituacaoCobranca.EmAberto, "Em aberto"), new(FiltroSituacaoCobranca.Vencidas, "Vencidas"),
        new(FiltroSituacaoCobranca.Recebidas, "Recebidas"), new(FiltroSituacaoCobranca.Canceladas, "Canceladas"),
    ];
    public static IReadOnlyList<Opcao<TipoCobranca?>> Tipos { get; } = [new(null, "Todos"), new(TipoCobranca.Honorario, "Honorários"), new(TipoCobranca.Avulsa, "Avulsas")];

    /// <summary>Período da pesquisa: vencimento de/até (datas; padrão, o ano corrente).</summary>
    [ObservableProperty] private DateTime? _vencimentoDe = new DateTime(DateTime.Today.Year, 1, 1);
    [ObservableProperty] private DateTime? _vencimentoAte = new DateTime(DateTime.Today.Year, 12, 31);
    [ObservableProperty] private Opcao<FiltroSituacaoCobranca>? _situacao = Situacoes[0];
    [ObservableProperty] private Opcao<TipoCobranca?>? _tipo = Tipos[0];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemSelecionada))] private CobrancaLinha? _selecionada;
    [ObservableProperty] private string _totais = "";
    [ObservableProperty] private string _clienteDoFiltro = "";
    [ObservableProperty] private string _kpiTotal = "R$ 0,00";
    [ObservableProperty] private string _kpiRecebido = "R$ 0,00";
    [ObservableProperty] private string _kpiAberto = "R$ 0,00";
    [ObservableProperty] private string _kpiVencido = "R$ 0,00";
    private IReadOnlyList<CobrancaLinha> _marcadas = [];

    /// <summary>As cobranças marcadas na lista (via caixa de seleção ou Ctrl/Shift + clique); Baixar, Renegociar e Excluir agem em todas.</summary>
    public IReadOnlyList<CobrancaLinha> Marcadas
    {
        get => _marcadas;
        set { _marcadas = value; OnPropertyChanged(nameof(TemSelecionada)); }
    }

    public bool TemSelecionada => Selecionada is not null || _marcadas.Count > 0 || Cobrancas.Any(c => c.Marcada);

    private List<CobrancaHonorario> EscolhidasParaAcao()
    {
        var flags = Cobrancas.Where(l => l.Marcada).Select(l => l.C).ToList();
        if (flags.Count > 0) return flags;
        if (Marcadas.Count > 0) return Marcadas.Select(l => l.C).ToList();
        return Selecionada?.C is { } c ? [c] : [];
    }

    [RelayCommand]
    private void MarcarTodasAbertas()
    {
        foreach (var l in Cobrancas) l.Marcada = l.C.Situacao == SituacaoCobranca.Aberta;
        OnPropertyChanged(nameof(TemSelecionada));
    }

    [RelayCommand]
    private void DesmarcarTodas()
    {
        foreach (var l in Cobrancas) l.Marcada = false;
        OnPropertyChanged(nameof(TemSelecionada));
    }
    public bool PodeEditar => Contexto.Pode(Permissao.EscritorioHonorarios);
    public void AtualizarPermissoes() => OnPropertyChanged(nameof(PodeEditar));

    partial void OnVencimentoDeChanged(DateTime? value) => Disparar(CarregarAsync);
    partial void OnVencimentoAteChanged(DateTime? value) => Disparar(CarregarAsync);
    partial void OnSituacaoChanged(Opcao<FiltroSituacaoCobranca>? value) => Disparar(CarregarAsync);
    partial void OnTipoChanged(Opcao<TipoCobranca?>? value) => Disparar(CarregarAsync);

    public async Task CarregarAsync()
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        var g = NovaGeracao();
        DateOnly? de = VencimentoDe is { } d ? DateOnly.FromDateTime(d) : null;
        DateOnly? ate = VencimentoAte is { } a ? DateOnly.FromDateTime(a) : null;
        if (de is { } x && ate is { } y && y < x) ate = x;
        // contratos com renovação automática cuja última parcela venceu lançam as parcelas do prazo seguinte
        if (Contexto.Pode(Permissao.EscritorioHonorarios)) await app.Escritorio().RenovarContratosAsync(empresa, DateOnly.FromDateTime(DateTime.Today), sessao.Id);
        // a tela é sempre de um cliente só: o escolhido no topo (Cliente:)
        var foco = Contexto.ClienteEmFocoId;
        var itens = foco is null ? [] : await app.Escritorio().ListarCobrancasAsync(empresa, null, false, sessao.Id, vencimentoDe: de, vencimentoAte: ate, pessoa: foco);
        if (!EhAtual(g)) return;
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var lista = itens.Where(c => c.PessoaId == foco && (Tipo?.Valor is not { } t || c.Tipo == t) && (Situacao?.Valor switch
        {
            FiltroSituacaoCobranca.EmAberto => c.Situacao == SituacaoCobranca.Aberta,
            FiltroSituacaoCobranca.Vencidas => c.Vencida(hoje),
            FiltroSituacaoCobranca.Recebidas => c.Situacao == SituacaoCobranca.Recebida,
            FiltroSituacaoCobranca.Canceladas => c.Situacao == SituacaoCobranca.Cancelada,
            _ => true,
        })).ToList();
        ClienteDoFiltro = foco is null ? "Escolha o cliente no topo da tela (Cliente:)." : $"Cobranças do cliente escolhido no topo: {Contexto.ClienteEmFocoNome}";
        var id = Selecionada?.C.Id;
        Marcadas = [];
        Cobrancas.Clear();
        foreach (var c in lista) Cobrancas.Add(new CobrancaLinha(c, () => OnPropertyChanged(nameof(TemSelecionada))));
        Selecionada = Cobrancas.FirstOrDefault(c => c.C.Id == id);
        var validas = lista.Where(c => c.Situacao != SituacaoCobranca.Cancelada).ToList();
        var vTotal = validas.Sum(c => c.Valor);
        var vRecebido = lista.Sum(c => c.ValorRecebido ?? 0);
        var vAberto = validas.Where(c => c.Situacao == SituacaoCobranca.Aberta).Sum(c => c.Valor);
        var vVencido = lista.Where(c => c.Vencida(hoje)).Sum(c => c.Valor);
        (KpiTotal, KpiRecebido, KpiAberto, KpiVencido) = ($"R$ {Formato.Moeda(vTotal)}", $"R$ {Formato.Moeda(vRecebido)}", $"R$ {Formato.Moeda(vAberto)}", $"R$ {Formato.Moeda(vVencido)}");
        Totais = $"{lista.Count} cobrança(s) · total {Formato.Moeda(vTotal)} · recebido {Formato.Moeda(vRecebido)} · "
                 + $"em aberto {Formato.Moeda(vAberto)} · vencido {Formato.Moeda(vVencido)}";
    }

    [RelayCommand]
    private Task NovoHonorarioAsync() => Lancamento.AbrirAsync(TipoCobranca.Honorario);

    [RelayCommand]
    private Task CobrancaAvulsaAsync() => Lancamento.AbrirAsync(TipoCobranca.Avulsa);

    /// <summary>Abre a cobrança selecionada para alterar competência, vencimento, valor e descrição (só as em aberto).</summary>
    [RelayCommand]
    private async Task AlterarAsync()
    {
        Erros.Clear();
        if (Selecionada?.C is not { } c) { Erros.Add("Selecione a cobrança na lista."); return; }
        if (c.Situacao != SituacaoCobranca.Aberta)
        {
            Erros.Add(c.Situacao == SituacaoCobranca.Recebida ? "A cobrança já foi baixada: estorne a baixa antes de alterar." : "A cobrança está cancelada: estorne para alterá-la.");
            return;
        }
        await Lancamento.AbrirAlteracaoAsync(c);
    }

    /// <summary>Carrega (de novo) as cobranças lançadas, com os filtros da tela: as geradas pelos contratos, os honorários e as avulsas.</summary>
    [RelayCommand]
    private async Task CarregarDadosAsync()
    {
        Erros.Clear();
        await CarregarAsync();
        Mensagem = $"{Cobrancas.Count} cobrança(s) carregada(s).";
    }

    [RelayCommand]
    private void Baixar()
    {
        Erros.Clear();
        var escolhidas = EscolhidasParaAcao();
        if (escolhidas.Count == 0) { Erros.Add("Marque ou selecione a cobrança na lista."); return; }
        var abertas = escolhidas.Where(x => x.Situacao == SituacaoCobranca.Aberta).ToList();
        if (abertas.Count == 0) { Erros.Add("Só cobranças em aberto podem ser baixadas."); return; }
        Baixa.Abrir(abertas, escolhidas.Count - abertas.Count);
    }

    [RelayCommand]
    private void Renegociar()
    {
        Erros.Clear();
        Mensagem = null;
        var escolhidas = EscolhidasParaAcao();
        if (escolhidas.Count == 0) { Erros.Add("Marque ou selecione ao menos uma cobrança em aberto para renegociar."); return; }
        var abertas = escolhidas.Where(x => x.Situacao == SituacaoCobranca.Aberta).ToList();
        if (abertas.Count == 0) { Erros.Add("Só cobranças em aberto podem ser renegociadas."); return; }
        if (abertas.Select(c => c.PessoaId).Distinct().Count() > 1)
        {
            Erros.Add("Selecione cobranças em aberto de um mesmo cliente para renegociar.");
            return;
        }
        Renegociacao.Abrir(abertas, escolhidas.Count - abertas.Count);
    }

    [RelayCommand]
    private Task EstornarAsync() => Alterar(SituacaoCobranca.Aberta, "Baixa estornada: a cobrança voltou a ficar em aberto.", c => c.Situacao != SituacaoCobranca.Aberta);

    [RelayCommand]
    private Task CancelarAsync() => Alterar(SituacaoCobranca.Cancelada, "Cobrança cancelada.", c => c.Situacao == SituacaoCobranca.Aberta);

    private Task Alterar(SituacaoCobranca nova, string msg, Func<CobrancaHonorario, bool> pode) => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Selecionada?.C is not { } c) { Erros.Add("Selecione a cobrança na lista."); return; }
        if (!pode(c)) { Erros.Add(nova == SituacaoCobranca.Cancelada ? "Só cobranças em aberto podem ser canceladas." : "A cobrança já está em aberto."); return; }
        if (nova == SituacaoCobranca.Cancelada
            && !await Contexto.ConfirmarAsync("Cancelar cobrança", $"Cancelar a cobrança de {c.PessoaNome} ({c.Competencia:MM/yyyy}, R$ {Formato.Moeda(c.Valor)})?", "Cancelar cobrança", "Voltar"))
            return;
        var r = await app.Escritorio().AlterarSituacaoAsync(empresa, c, nova, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await CarregarAsync();
        Mensagem = msg;
    }, Permissao.EscritorioHonorarios);

    /// <summary>Exclui as cobranças marcadas na lista (ou a selecionada), depois de confirmar; as recebidas ficam (estorne a baixa antes).</summary>
    [RelayCommand]
    private Task ExcluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var alvos = EscolhidasParaAcao();
        if (alvos.Count == 0) { Erros.Add("Marque ou selecione a cobrança na lista."); return; }
        var podem = alvos.Where(c => c.Situacao != SituacaoCobranca.Recebida).ToList();
        var recebidas = alvos.Count - podem.Count;
        if (podem.Count == 0) { Erros.Add("As cobranças escolhidas já foram baixadas: estorne a baixa antes de excluir."); return; }
        var texto = podem.Count == 1
            ? $"Excluir a cobrança de {podem[0].PessoaNome} ({podem[0].Competencia:MM/yyyy}, {Formato.Moeda(podem[0].Valor)})?"
            : $"Excluir as {podem.Count} cobranças selecionadas (total {Formato.Moeda(podem.Sum(c => c.Valor))})?";
        if (recebidas > 0) texto += $"\n{recebidas} cobrança(s) já recebida(s) não será(ão) excluída(s): estorne a baixa antes.";
        if (!await Contexto.ConfirmarAsync(podem.Count == 1 ? "Excluir cobrança" : "Excluir cobranças", texto, "Excluir", "Cancelar")) return;
        var r = await app.Escritorio().ExcluirCobrancasAsync(empresa, podem.Select(c => c.Id).ToList(), usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        Selecionada = null;
        await CarregarAsync();
        Mensagem = (r.Valor == 1 ? "Cobrança excluída." : $"{r.Valor} cobranças excluídas.")
                   + (recebidas > 0 ? $" {recebidas} recebida(s) não foram excluídas (estorne a baixa antes)." : "");
    }, Permissao.EscritorioHonorarios);

    internal async Task AposLancarAsync(string mensagem)
    {
        await CarregarAsync();
        Mensagem = mensagem;
    }
}

/// <summary>
/// Janela "Novo honorário" / "Cobrança avulsa" / "Alterar cobrança": cliente, competência (digitada mm/aaaa), valor, dia do vencimento,
/// regime (competência: vence no mês seguinte; caixa: no mesmo mês), pagamento à vista (já entra recebida, vencendo na data do pagamento),
/// frequência e parcelas, com a prévia. Na alteração: competência, vencimento (digitado dd/mm/aaaa), valor e descrição.
/// </summary>
public partial class LancamentoCobrancaViewModel(IContexto contexto, HonorariosViewModel tela) : ModuloViewModel(contexto), IComFicha
{
    public ObservableCollection<Opcao<long?>> Clientes { get; } = [];
    public ObservableCollection<PreviaParcela> Previa { get; } = [];
    public static IReadOnlyList<Opcao<FrequenciaParcelas>> Frequencias { get; } =
        [.. Enum.GetValues<FrequenciaParcelas>().Select(f => new Opcao<FrequenciaParcelas>(f, f.Rotulo()))];

    private CobrancaHonorario? _alterando;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TituloFicha), nameof(EhAvulsa), nameof(DicaDescricao))] private TipoCobranca _tipo;
    [ObservableProperty] private bool _fichaAberta;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TituloFicha), nameof(EhNovo), nameof(MostraParcelamento), nameof(MostraQuantidade), nameof(MostraVencimento),
                                                   nameof(MostraDia), nameof(MostraRegime), nameof(TextoBotao))] private bool _emAlteracao;
    [ObservableProperty] private Opcao<long?>? _cliente;
    [ObservableProperty] private string _descricao = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CompetenciaTexto))] private DateTime? _competencia = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private string _valor = "";
    [ObservableProperty] private decimal? _dia = 10;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(MostraQuantidade))] private Opcao<FrequenciaParcelas>? _frequencia = Frequencias[1];
    [ObservableProperty] private decimal? _quantidade = 12;
    [ObservableProperty] private string _resumo = "";
    /// <summary>Regime de competência: o vencimento fica no mês seguinte ao da competência (padrão).</summary>
    [ObservableProperty] private bool _regimeCompetencia = true;
    /// <summary>Regime de caixa: o vencimento fica no mesmo mês da competência.</summary>
    [ObservableProperty] private bool _regimeCaixa;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(MostraParcelamento), nameof(MostraQuantidade), nameof(MostraDia), nameof(MostraRegime))] private bool _aVista;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(DataPagamentoTexto))] private DateTime? _dataPagamento = DateTime.Today;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(VencimentoTexto))] private DateTime? _vencimento;

    /// <summary>Competência digitada (mm/aaaa); a data do pagamento e o vencimento, dd/mm/aaaa.</summary>
    public string CompetenciaTexto { get => Competencia?.ToString("MM/yyyy") ?? ""; set { if (Ext.LerMes(value) is { } d) Competencia = d; } }
    public string DataPagamentoTexto { get => DataPagamento?.ToString("dd/MM/yyyy") ?? ""; set { if (Ext.LerData(value) is { } d) DataPagamento = d; } }
    public string VencimentoTexto { get => Vencimento?.ToString("dd/MM/yyyy") ?? ""; set { if (Ext.LerData(value) is { } d) Vencimento = d; } }

    public string TituloFicha => EmAlteracao ? "Alterar cobrança" : Tipo == TipoCobranca.Avulsa ? "Cobrança avulsa" : "Novo honorário";
    public string TextoBotao => EmAlteracao ? "Gravar" : "Lançar";
    public bool EhAvulsa => Tipo == TipoCobranca.Avulsa;
    public bool EhNovo => !EmAlteracao;
    public string DicaDescricao => EhAvulsa ? "Serviço cobrado (ex.: abertura de empresa, IRPF, consultoria)" : "Opcional (ex.: honorário 2027)";
    public bool MostraParcelamento => !EmAlteracao && !AVista;
    public bool MostraQuantidade => MostraParcelamento && Frequencia?.Valor != FrequenciaParcelas.Unica;
    public bool MostraDia => MostraParcelamento;
    public bool MostraRegime => MostraParcelamento;
    public bool MostraVencimento => EmAlteracao;

    partial void OnClienteChanged(Opcao<long?>? value) => AtualizarPrevia();
    partial void OnCompetenciaChanged(DateTime? value) => AtualizarPrevia();
    partial void OnValorChanged(string value) => AtualizarPrevia();
    partial void OnDiaChanged(decimal? value) => AtualizarPrevia();
    partial void OnFrequenciaChanged(Opcao<FrequenciaParcelas>? value) => AtualizarPrevia();
    partial void OnQuantidadeChanged(decimal? value) => AtualizarPrevia();
    partial void OnAVistaChanged(bool value) => AtualizarPrevia();
    partial void OnDataPagamentoChanged(DateTime? value) => AtualizarPrevia();
    partial void OnVencimentoChanged(DateTime? value) => AtualizarPrevia();
    partial void OnDescricaoChanged(string value) => AtualizarPrevia();

    // as duas caixas se excluem: marcar uma desmarca a outra, e uma delas fica sempre marcada
    partial void OnRegimeCompetenciaChanged(bool value) { if (RegimeCaixa == value) RegimeCaixa = !value; AtualizarPrevia(); }
    partial void OnRegimeCaixaChanged(bool value) { if (RegimeCompetencia == value) RegimeCompetencia = !value; AtualizarPrevia(); }

    /// <summary>Abre a janela em branco para um honorário ou uma cobrança avulsa (os campos voltam ao padrão; o regime escolhido por último fica).</summary>
    public async Task AbrirAsync(TipoCobranca tipo)
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        FichaAberta = false;
        Erros.Clear();
        Mensagem = null;
        _alterando = null;
        EmAlteracao = false;
        Tipo = tipo;
        await ListaPessoas.Preencher(Clientes, app, empresa, sessao.Id, "(escolha o cliente)");
        Cliente = Clientes.FirstOrDefault(c => c.Valor == Contexto.ClienteEmFocoId) ?? Clientes[0];
        (Descricao, Valor, Dia, AVista, DataPagamento, Vencimento) = ("", "", 10, false, DateTime.Today, null);
        Competencia = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        Frequencia = tipo == TipoCobranca.Avulsa ? Frequencias[0] : Frequencias[1];
        Quantidade = tipo == TipoCobranca.Avulsa ? 1 : 12;
        // honorário: valor e dia do contrato do cliente, se houver
        if (tipo == TipoCobranca.Honorario && Cliente?.Valor is { } pessoa
            && (await app.Escritorio().ListarHonorariosAsync(empresa, sessao.Id)).FirstOrDefault(h => h.PessoaId == pessoa) is { } h)
            (Valor, Dia) = (Formato.Moeda(h.Valor), h.DiaVencimento);
        AtualizarPrevia();
        FichaAberta = true;
    }

    /// <summary>Abre a cobrança em aberto para alterar competência, vencimento, valor e descrição.</summary>
    public async Task AbrirAlteracaoAsync(CobrancaHonorario c)
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        FichaAberta = false;
        Erros.Clear();
        Mensagem = null;
        _alterando = c;
        EmAlteracao = true;
        Tipo = c.Tipo;
        await ListaPessoas.Preencher(Clientes, app, empresa, sessao.Id, "(escolha o cliente)");
        Cliente = Clientes.FirstOrDefault(x => x.Valor == c.PessoaId) ?? Clientes[0];
        (Descricao, Valor, AVista) = (c.Descricao ?? "", Formato.Moeda(c.Valor), false);
        Competencia = Ext.Dt(c.Competencia);
        Vencimento = Ext.Dt(c.Vencimento);
        AtualizarPrevia();
        FichaAberta = true;
    }

    private IReadOnlyList<CobrancaHonorario> Parcelas()
    {
        var descricao = string.IsNullOrWhiteSpace(Descricao) ? null : Descricao.Trim();
        var valor = Formato.LerValor(Valor) ?? 0;
        if (_alterando is { } c)
            return [c with { Competencia = RegrasEscritorio.Mes(Ext.Dia(Competencia)), Vencimento = Ext.Dia(Vencimento), Valor = valor, Descricao = descricao }];
        return RegrasEscritorio.Parcelas(Cliente?.Valor ?? 0, Ext.Dia(Competencia), valor, (int)(Dia ?? 10), Frequencia?.Valor ?? FrequenciaParcelas.Unica,
                                         (int)(Quantidade ?? 1), Tipo, descricao, vencimentoNoMesSeguinte: RegimeCompetencia,
                                         pagoAVistaEm: AVista ? Ext.Dia(DataPagamento) : null);
    }

    private void AtualizarPrevia()
    {
        var p = Parcelas();
        Previa.Clear();
        foreach (var c in p.Take(60)) Previa.Add(new PreviaParcela(c.ParcelaTexto is { Length: > 0 } t ? t : "única", c.Competencia.ToString("MM/yyyy"), c.Vencimento.ToString("dd/MM/yyyy"), Formato.Moeda(c.Valor)));
        Resumo = EmAlteracao ? $"Competência {p[0].Competencia:MM/yyyy}, vencimento {p[0].Vencimento:dd/MM/yyyy}, {Formato.Moeda(p[0].Valor)}."
               : AVista ? $"Pagamento à vista: a cobrança de {Formato.Moeda(p[0].Valor)} entra já recebida em {p[0].Vencimento:dd/MM/yyyy} (o vencimento é a data do pagamento)."
               : p.Count == 1 ? $"1 cobrança de {Formato.Moeda(p[0].Valor)}, vencimento {p[0].Vencimento:dd/MM/yyyy}."
               : $"{p.Count} parcelas de {Formato.Moeda(p[0].Valor)} (total {Formato.Moeda(p.Sum(x => x.Valor))}), de {p[0].Competencia:MM/yyyy} a {p[^1].Competencia:MM/yyyy}, "
                 + $"vencimento no dia {(int)(Dia ?? 10)} {(RegimeCompetencia ? "do mês seguinte ao da competência" : "do próprio mês da competência")} (nos meses mais curtos, no último dia).";
    }

    [RelayCommand]
    private Task LancarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Cliente?.Valor is null) { Erros.Add("Escolha o cliente."); return; }
        if (Competencia is null) { Erros.Add("Informe a competência (mês/ano)."); return; }
        if (_alterando is not null)
        {
            if (Vencimento is null) { Erros.Add("Informe o vencimento (dia/mês/ano)."); return; }
            var ra = await app.Escritorio().AlterarCobrancaAsync(empresa, Parcelas()[0], usuario);
            if (!ra.Sucesso) { MostrarResultado(ra, ""); return; }
            FichaAberta = false;
            await tela.AposLancarAsync("Cobrança alterada.");
            return;
        }
        if (AVista && DataPagamento is null) { Erros.Add("Informe a data do pagamento."); return; }
        if (!AVista && Dia is not (>= 1 and <= 31)) { Erros.Add("Dia do vencimento: de 1 a 31."); return; }
        var r = await app.Escritorio().LancarCobrancasAsync(empresa, Parcelas(), usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        FichaAberta = false;
        await tela.AposLancarAsync(AVista ? $"{TituloFicha}: pagamento à vista lançado e já baixado."
                                   : r.Valor == 1 ? $"{TituloFicha}: cobrança lançada." : $"{TituloFicha}: {r.Valor} parcelas lançadas.");
    }, Permissao.EscritorioHonorarios);

    [RelayCommand]
    public void FecharFicha() => FichaAberta = false;
}

/// <summary>Título listado na janela de baixa múltipla.</summary>
public sealed record ItemBaixa(string Competencia, string Descricao, string Vencimento, string Valor);

/// <summary>Janela "Baixar cobrança(s)": baixa um ou vários títulos selecionados, com juros e multa opcionais e observação.</summary>
public partial class BaixaCobrancaViewModel(IContexto contexto, HonorariosViewModel tela) : ModuloViewModel(contexto), IComFicha
{
    private IReadOnlyList<CobrancaHonorario> _cobrancas = [];
    private bool _atualizandoValor;

    public ObservableCollection<ItemBaixa> Itens { get; } = [];

    [ObservableProperty] private bool _fichaAberta;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TituloFicha), nameof(EmLote), nameof(Unica), nameof(RotuloValorRecebido))] private int _quantidade;
    [ObservableProperty] private string _descricaoCobranca = "";
    [ObservableProperty] private string _valorPrincipal = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemAvisoIgnoradas))] private string _avisoIgnoradas = "";
    [ObservableProperty] private DateTime? _data = DateTime.Today;
    [ObservableProperty] private string _juros = "";
    [ObservableProperty] private string _multa = "";
    [ObservableProperty] private string _valor = "";
    [ObservableProperty] private string _observacao = "";

    public string TituloFicha => Quantidade > 1 ? $"Baixar {Quantidade} cobranças" : "Baixar cobrança";
    public bool EmLote => Quantidade > 1;
    public bool Unica => Quantidade <= 1;
    public bool TemAvisoIgnoradas => !string.IsNullOrWhiteSpace(AvisoIgnoradas);
    public string RotuloValorRecebido => EmLote ? "Total recebido" : "Valor recebido";

    partial void OnJurosChanged(string value) => RecalcularTotal();
    partial void OnMultaChanged(string value) => RecalcularTotal();

    private void RecalcularTotal()
    {
        if (_cobrancas.Count == 0 || _atualizandoValor) return;
        var j = Formato.LerValor(Juros) ?? 0m;
        var m = Formato.LerValor(Multa) ?? 0m;
        if (j < 0 || m < 0) return;
        _atualizandoValor = true;
        try { Valor = Formato.Moeda(_cobrancas.Sum(x => x.Valor) + j + m); }
        finally { _atualizandoValor = false; }
    }

    public void Abrir(CobrancaHonorario c) => Abrir([c]);

    public void Abrir(IReadOnlyList<CobrancaHonorario> cobrancas, int ignoradas = 0)
    {
        _cobrancas = cobrancas;
        Quantidade = cobrancas.Count;
        Erros.Clear();
        Mensagem = null;
        Itens.Clear();
        foreach (var item in cobrancas)
        {
            var desc = (item.Descricao ?? (item.Tipo == TipoCobranca.Honorario ? "Honorários" : item.Tipo.Rotulo()))
                       + (item.ParcelaTexto is { Length: > 0 } p ? $" ({p})" : "");
            Itens.Add(new ItemBaixa(item.Competencia.ToString("MM/yyyy"), desc, item.Vencimento.ToString("dd/MM/yyyy"), Formato.Moeda(item.Valor)));
        }
        var principal = cobrancas.Sum(x => x.Valor);
        ValorPrincipal = $"R$ {Formato.Moeda(principal)}";
        if (cobrancas.Count == 1)
        {
            var c = cobrancas[0];
            DescricaoCobranca = $"{c.PessoaNome} · {(c.Descricao ?? (c.Tipo == TipoCobranca.Honorario ? "Honorários" : c.Tipo.Rotulo()))}"
                                + $"{(c.ParcelaTexto is { Length: > 0 } p ? $" (parcela {p})" : "")} · competência {c.Competencia:MM/yyyy} · "
                                + $"vencimento {c.Vencimento:dd/MM/yyyy} · R$ {Formato.Moeda(c.Valor)}";
        }
        else
        {
            DescricaoCobranca = $"{cobrancas[0].PessoaNome} · {cobrancas.Count} títulos selecionados · soma dos títulos: R$ {Formato.Moeda(principal)}";
        }
        AvisoIgnoradas = ignoradas > 0 ? $"{ignoradas} cobrança(s) já baixada(s) ou cancelada(s) na seleção foi(ram) ignorada(s)." : "";
        _atualizandoValor = true;
        try
        {
            Data = DateTime.Today;
            (Juros, Multa, Observacao) = ("", "", "");
            Valor = Formato.Moeda(principal);
        }
        finally { _atualizandoValor = false; }
        FichaAberta = true;
    }

    [RelayCommand]
    private Task ConfirmarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (_cobrancas.Count == 0) return;
        decimal juros = 0m, multa = 0m;
        if (!string.IsNullOrWhiteSpace(Juros))
        {
            if (Formato.LerValor(Juros) is not { } j || j < 0) { Erros.Add("Informe um valor válido para os juros."); return; }
            juros = j;
        }
        if (!string.IsNullOrWhiteSpace(Multa))
        {
            if (Formato.LerValor(Multa) is not { } m || m < 0) { Erros.Add("Informe um valor válido para a multa."); return; }
            multa = m;
        }
        var valorTotal = Formato.LerValor(Valor) ?? 0m;
        var r = await app.Escritorio().ReceberLoteAsync(empresa, _cobrancas, Ext.Dia(Data), valorTotal, usuario, observacao: Observacao, juros: juros, multa: multa);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        FichaAberta = false;
        var texto = r.Valor == 1
            ? $"Baixa registrada: {Formato.Moeda(valorTotal)} em {Ext.Dia(Data):dd/MM/yyyy}."
            : $"Baixa registrada para {r.Valor} cobranças: total {Formato.Moeda(valorTotal)} em {Ext.Dia(Data):dd/MM/yyyy}.";
        await tela.AposLancarAsync(texto);
    }, Permissao.EscritorioHonorarios);

    [RelayCommand]
    public void FecharFicha() => FichaAberta = false;
}

/// <summary>Janela "Renegociar parcela(s)": cancela títulos em aberto de um cliente e gera novas parcelas com juros, multa e desconto.</summary>
public partial class RenegociacaoCobrancaViewModel(IContexto contexto, HonorariosViewModel tela) : ModuloViewModel(contexto), IComFicha
{
    private IReadOnlyList<CobrancaHonorario> _cobrancas = [];

    public ObservableCollection<ItemBaixa> Itens { get; } = [];
    public static IReadOnlyList<Opcao<int>> Periodicidades { get; } =
    [
        new(0, "Mensal"),
        new(15, "Quinzenal (15 dias)"),
        new(7, "Semanal (7 dias)"),
        new(30, "A cada 30 dias"),
    ];

    [ObservableProperty] private bool _fichaAberta;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TituloFicha))] private int _quantidade;
    [ObservableProperty] private string _resumoOriginais = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemAvisoIgnoradas))] private string _avisoIgnoradas = "";
    [ObservableProperty] private string _juros = "";
    [ObservableProperty] private string _multa = "";
    [ObservableProperty] private string _desconto = "";
    [ObservableProperty] private string _totalRenegociado = "R$ 0,00";
    [ObservableProperty] private decimal? _parcelas = 2;
    [ObservableProperty] private DateTime? _primeiroVencimento = DateTime.Today.AddMonths(1);
    [ObservableProperty] private Opcao<int>? _periodicidade = Periodicidades[0];
    [ObservableProperty] private string _descricao = "Renegociação de honorários";
    [ObservableProperty] private string _observacao = "";
    [ObservableProperty] private string _previaParcelamento = "";

    public string TituloFicha => Quantidade > 1 ? $"Renegociar {Quantidade} parcelas" : "Renegociar parcela";
    public bool TemAvisoIgnoradas => !string.IsNullOrWhiteSpace(AvisoIgnoradas);

    partial void OnJurosChanged(string value) => Recalcular();
    partial void OnMultaChanged(string value) => Recalcular();
    partial void OnDescontoChanged(string value) => Recalcular();
    partial void OnParcelasChanged(decimal? value) => Recalcular();
    partial void OnPrimeiroVencimentoChanged(DateTime? value) => Recalcular();
    partial void OnPeriodicidadeChanged(Opcao<int>? value) => Recalcular();

    private void Recalcular()
    {
        if (_cobrancas.Count == 0) return;
        var principal = _cobrancas.Sum(x => x.Valor);
        var j = Math.Max(0m, Formato.LerValor(Juros) ?? 0m);
        var m = Math.Max(0m, Formato.LerValor(Multa) ?? 0m);
        var d = Math.Max(0m, Formato.LerValor(Desconto) ?? 0m);
        var total = Dinheiro.Arredondar(principal + j + m - d);
        TotalRenegociado = $"R$ {Formato.Moeda(Math.Max(0m, total))}";
        var n = Math.Clamp((int)(Parcelas ?? 1), 1, 60);
        if (total <= 0)
        {
            PreviaParcelamento = "O total renegociado deve ser maior que zero.";
            return;
        }
        var novas = RegrasEscritorio.RenegociarParcelas(_cobrancas, j, m, d, n, Ext.Dia(PrimeiroVencimento), Periodicidade?.Valor ?? 0, Descricao);
        var ultima = novas[^1].Vencimento;
        PreviaParcelamento = n == 1
            ? $"1 parcela de R$ {Formato.Moeda(novas[0].Valor)} · vencimento em {novas[0].Vencimento:dd/MM/yyyy}"
            : $"{n}x de R$ {Formato.Moeda(novas[^1].Valor)}" + (novas[0].Valor != novas[^1].Valor ? $" (1ª de R$ {Formato.Moeda(novas[0].Valor)})" : "")
              + $" · 1º venc. {novas[0].Vencimento:dd/MM/yyyy} · último {ultima:dd/MM/yyyy}";
    }

    public void Abrir(IReadOnlyList<CobrancaHonorario> cobrancas, int ignoradas = 0)
    {
        _cobrancas = cobrancas;
        Quantidade = cobrancas.Count;
        Erros.Clear();
        Mensagem = null;
        Itens.Clear();
        foreach (var item in cobrancas)
        {
            var desc = (item.Descricao ?? (item.Tipo == TipoCobranca.Honorario ? "Honorários" : item.Tipo.Rotulo()))
                       + (item.ParcelaTexto is { Length: > 0 } p ? $" ({p})" : "");
            Itens.Add(new ItemBaixa(item.Competencia.ToString("MM/yyyy"), desc, item.Vencimento.ToString("dd/MM/yyyy"), Formato.Moeda(item.Valor)));
        }
        var principal = cobrancas.Sum(x => x.Valor);
        ResumoOriginais = $"{cobrancas[0].PessoaNome} · {cobrancas.Count} {(cobrancas.Count == 1 ? "parcela selecionada" : "parcelas selecionadas")} · principal: R$ {Formato.Moeda(principal)}";
        AvisoIgnoradas = ignoradas > 0 ? $"{ignoradas} cobrança(s) já baixada(s) ou cancelada(s) na seleção foi(ram) ignorada(s)." : "";
        (Juros, Multa, Desconto, Observacao) = ("", "", "", "");
        Parcelas = Math.Clamp(Math.Max(2, cobrancas.Count), 1, 60);
        PrimeiroVencimento = DateTime.Today.AddMonths(1);
        Periodicidade = Periodicidades[0];
        Descricao = "Renegociação de honorários";
        Recalcular();
        FichaAberta = true;
    }

    [RelayCommand]
    private Task ConfirmarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (_cobrancas.Count == 0) return;
        decimal juros = 0m, multa = 0m, desconto = 0m;
        if (!string.IsNullOrWhiteSpace(Juros))
        {
            if (Formato.LerValor(Juros) is not { } j || j < 0) { Erros.Add("Informe um valor válido para os juros."); return; }
            juros = j;
        }
        if (!string.IsNullOrWhiteSpace(Multa))
        {
            if (Formato.LerValor(Multa) is not { } m || m < 0) { Erros.Add("Informe um valor válido para a multa."); return; }
            multa = m;
        }
        if (!string.IsNullOrWhiteSpace(Desconto))
        {
            if (Formato.LerValor(Desconto) is not { } d || d < 0) { Erros.Add("Informe um valor válido para o desconto."); return; }
            desconto = d;
        }
        var n = (int)(Parcelas ?? 1);
        var r = await app.Escritorio().RenegociarCobrancasAsync(
            empresa, _cobrancas, juros, multa, desconto, n, Ext.Dia(PrimeiroVencimento), usuario,
            Periodicidade?.Valor ?? 0, Descricao, Observacao);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        FichaAberta = false;
        var total = r.Valor.Sum(x => x.Valor);
        await tela.AposLancarAsync($"Renegociação concluída: {_cobrancas.Count} parcela(s) cancelada(s) e {r.Valor.Count} nova(s) parcela(s) gerada(s) (total R$ {Formato.Moeda(total)}).");
    }, Permissao.EscritorioHonorarios);

    [RelayCommand]
    public void FecharFicha() => FichaAberta = false;
}

// ---------------------------------------------------------------------------------------------- gerador de contratos

public sealed record ContratoLinha(ContratoEscritorio C)
{
    public int Numero => C.Numero;
    public string Tipo => C.Modelo == ModeloContrato.Cliente ? "Cliente" : "Fornecedor";
    public string Parte => C.PessoaNome ?? "";
    public string Valor => Formato.Moeda(C.Valor);
    public string Periodicidade => C.Periodicidade.Rotulo();
    public string Vigencia => C.Fim is { } f ? $"{C.Inicio:dd/MM/yyyy} a {f:dd/MM/yyyy}" : $"desde {C.Inicio:dd/MM/yyyy}";
    public string Situacao => C.Ativo ? "Ativo" : "Encerrado";
}

/// <summary>
/// Contratos › Gerador de contratos: monta o contrato de prestação de serviços contábeis (cliente) ou de fornecimento (fornecedor) com os
/// dados do escritório e do cadastro próprio, permite ajustar o texto, grava numerado e gera o PDF para assinatura.
/// </summary>
public partial class ContratosViewModel(IContexto contexto) : ModuloComFichaViewModel(contexto)
{
    /// <summary>A tela mostra a lista; a ficha do registro abre numa janela por cima.</summary>
    public override string TituloFicha => Selecionado is { } s ? $"Contrato nº {s.Numero}" : "Novo contrato";
    protected override bool HaRegistroParaAbrir => Selecionado is not null;
    protected override string AvisoSelecione => "Selecione o contrato na lista.";
    protected override void AoDescartarFicha() { if (Selecionado is { } s) OnSelecionadoChanged(s); else LimparFormulario(); }

    public ObservableCollection<ContratoLinha> Lista { get; } = [];
    public ObservableCollection<Opcao<long?>> Partes { get; } = [];
    public static IReadOnlyList<Opcao<ModeloContrato>> Modelos { get; } = [new(ModeloContrato.Cliente, "Cliente: prestação de serviços contábeis")];
    public static IReadOnlyList<Opcao<Periodicidade>> Periodicidades { get; } = [.. Enum.GetValues<Periodicidade>().Select(p => new Opcao<Periodicidade>(p, p.Rotulo()))];
    public static IReadOnlyList<string> Indices { get; } = ["NENHUM", "IPCA", "IGPM", "INPC", "SALARIO"];
    private IReadOnlyList<PessoaEscritorio> _pessoas = [];

    [ObservableProperty] private ContratoLinha? _selecionado;
    [ObservableProperty] private Opcao<ModeloContrato>? _modelo = Modelos[0];
    [ObservableProperty] private Opcao<long?>? _parte;
    [ObservableProperty] private string _objeto = GeradorContratos.ObjetoPadrao(ModeloContrato.Cliente);
    [ObservableProperty] private string _valor = "";
    [ObservableProperty] private Opcao<Periodicidade>? _periodicidade = Periodicidades[0];
    [ObservableProperty] private decimal? _dia = 10;
    [ObservableProperty] private DateTime? _inicio = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime? _fim = Ext.Dt(RegrasEscritorio.FimPeloPrazo(new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1), 12)!.Value);
    /// <summary>Prazo do contrato em meses (padrão 12): preenche o fim da vigência e diz quantas parcelas o contrato gera.</summary>
    [ObservableProperty] private decimal? _prazoMeses = 12;
    /// <summary>Ao vencer a última parcela, o contrato lança sozinho as parcelas do prazo seguinte.</summary>
    [ObservableProperty] private bool _renovacaoAutomatica;
    /// <summary>As parcelas já lançadas pelo contrato (quantas e até quando).</summary>
    [ObservableProperty] private string _resumoParcelas = "";
    /// <summary>Vencimento das parcelas geradas: no mês seguinte ao da competência (padrão) ou no mesmo mês (regime de caixa).</summary>
    [ObservableProperty] private bool _regimeCompetencia = true;
    [ObservableProperty] private bool _regimeCaixa;
    private bool _carregandoFicha;
    [ObservableProperty] private string _indice = "IPCA";
    [ObservableProperty] private string _foro = "";
    [ObservableProperty] private string _texto = "";
    [ObservableProperty] private bool _ativo = true;

    public bool PodeEditar => Contexto.Pode(Permissao.EscritorioHonorarios);
    public void AtualizarPermissoes() => OnPropertyChanged(nameof(PodeEditar));

    partial void OnPrazoMesesChanged(decimal? value) => AjustarFim();
    partial void OnInicioChanged(DateTime? value) => AjustarFim();
    partial void OnRegimeCompetenciaChanged(bool value) { if (RegimeCaixa == value) RegimeCaixa = !value; }
    partial void OnRegimeCaixaChanged(bool value) { if (RegimeCompetencia == value) RegimeCompetencia = !value; }

    private void AjustarFim()
    {
        if (_carregandoFicha || Inicio is null || PrazoMeses is not { } p) return;
        Fim = RegrasEscritorio.FimPeloPrazo(Ext.Dia(Inicio), (int)p) is { } f ? Ext.Dt(f) : null;
    }

    private int PrazoParaParcelas => PrazoMeses is { } p and > 0 ? (int)p : 12;

    private async Task AtualizarResumoParcelasAsync()
    {
        if (Selecionado?.C is not { } c || Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa)
        { ResumoParcelas = "Nenhuma parcela lançada. Gerar parcelas do contrato grava o contrato e lança as parcelas do prazo."; return; }
        var ps = await app.Escritorio().ParcelasDoContratoAsync(empresa, c.Id, sessao.Id);
        ResumoParcelas = ps.Count == 0
            ? "Nenhuma parcela lançada. Gerar parcelas do contrato lança as parcelas do prazo."
            : $"{ps.Count} parcela(s) lançada(s), de {ps[0].Competencia:MM/yyyy} a {ps[^1].Competencia:MM/yyyy} (última vence em {ps[^1].Vencimento:dd/MM/yyyy}). "
              + (c.RenovacaoAutomatica ? "Com a renovação automática, o prazo seguinte é lançado sozinho quando a última vencer." : "Estender parcelas lança o prazo seguinte.");
    }

    partial void OnModeloChanged(Opcao<ModeloContrato>? value)
    {
        if (value is null) return;
        if (Selecionado is null) Objeto = GeradorContratos.ObjetoPadrao(value.Valor);
        PreencherPartes();
    }

    private void PreencherPartes()
    {
        var atual = Parte?.Valor;
        var cliente = Modelo?.Valor != ModeloContrato.Fornecedor;
        Partes.Clear();
        Partes.Add(new Opcao<long?>(null, cliente ? "(escolha o contratante)" : "(escolha o fornecedor)"));
        foreach (var p in _pessoas.Where(p => p.Ativo && (cliente ? p.Cliente : p.Fornecedor))) Partes.Add(new Opcao<long?>(p.Id, $"{p.Codigo} – {p.Nome}"));
        Parte = Partes.FirstOrDefault(p => p.Valor == atual) ?? Partes[0];
    }

    partial void OnSelecionadoChanged(ContratoLinha? value)
    {
        if (value?.C is not { } c) return;
        Modelo = Modelos.First(m => m.Valor == c.Modelo);
        Parte = Partes.FirstOrDefault(p => p.Valor == c.PessoaId) ?? Partes.FirstOrDefault();
        _carregandoFicha = true;
        try
        {
            (Objeto, Valor, Dia, Inicio, Fim, Indice, Foro, Texto, Ativo) =
                (c.Objeto, Formato.Num(c.Valor), c.DiaVencimento, Ext.Dt(c.Inicio), c.Fim is { } f ? Ext.Dt(f) : null, c.IndiceReajuste, c.Foro ?? "", c.Texto, c.Ativo);
            (PrazoMeses, RenovacaoAutomatica) = (c.PrazoMeses, c.RenovacaoAutomatica);
        }
        finally { _carregandoFicha = false; }
        Periodicidade = Periodicidades.First(p => p.Valor == c.Periodicidade);
        _ = AtualizarResumoParcelasAsync();
    }

    public async Task CarregarAsync()
    {
        if (Contexto.App is not { } app || Contexto.Sessao is not { } sessao || Contexto.EmpresaId is not { } empresa) return;
        var g = NovaGeracao();
        var contratos = await app.Escritorio().ListarContratosAsync(empresa, sessao.Id);
        var pessoas = await app.Escritorio().ListarPessoasAsync(empresa, sessao.Id);
        if (!EhAtual(g)) return;
        if (Contexto.ClienteEmFocoId is { } foco) contratos = contratos.Where(c => c.PessoaId == foco).ToList();   // cliente em foco na barra
        _pessoas = pessoas;
        PreencherPartes();
        var id = Selecionado?.C.Id;
        Lista.Clear();
        foreach (var c in contratos) Lista.Add(new ContratoLinha(c));
        Selecionado = Lista.FirstOrDefault(l => l.C.Id == id);
    }

    private ContratoEscritorio Montar(long id = 0, int numero = 0) =>
        new(id, numero, Parte?.Valor ?? 0, Modelo?.Valor ?? ModeloContrato.Cliente, Objeto, Formato.LerValor(Valor) ?? 0, Periodicidade?.Valor ?? Escritorio.Periodicidade.Mensal,
            Dia is { } d ? (int)d : null, Ext.Dia(Inicio), Fim is { } f ? DateOnly.FromDateTime(f) : null, Indice, Foro, Texto, Ativo,
            PrazoMeses: PrazoParaParcelas, RenovacaoAutomatica: RenovacaoAutomatica);

    [RelayCommand]
    private void Novo()
    {
        LimparFormulario();
        // o contratante já vem com o cliente escolhido no topo (Cliente:)
        if (Partes.FirstOrDefault(p => p.Valor is not null && p.Valor == Contexto.ClienteEmFocoId) is { } foco) Parte = foco;
        AbrirFichaNova();
        Mensagem = "Preencha as condições; Gerar parcelas do contrato grava e lança as parcelas, e a aba Texto do contrato gera o texto.";
    }

    private void LimparFormulario()
    {
        Selecionado = null;
        Modelo = Modelos[0];
        Objeto = GeradorContratos.ObjetoPadrao(ModeloContrato.Cliente);
        (Valor, Dia, Indice, Foro, Texto, Ativo, RenovacaoAutomatica) = ("", 10, "IPCA", "", "", true, false);
        Inicio = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        PrazoMeses = 12;
        AjustarFim();
        ResumoParcelas = "Nenhuma parcela lançada. Gerar parcelas do contrato grava o contrato e lança as parcelas do prazo.";
        Periodicidade = Periodicidades[0];
    }

    /// <summary>
    /// Gerar parcelas do contrato: grava o contrato (com o texto, se ainda não houver) e lança as parcelas do prazo (valor, periodicidade e
    /// dia, a partir do mês do início) em Financeiro › Honorários, depois de confirmar. Recusa se o contrato já tem parcelas.
    /// </summary>
    [RelayCommand]
    private Task GerarParcelasAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (_pessoas.FirstOrDefault(p => p.Id == Parte?.Valor) is not { } pessoa) { Erros.Add("Escolha o cliente no topo da tela (Cliente:)."); return; }
        var previa = Montar(Selecionado?.C.Id ?? 0, Selecionado?.C.Numero ?? 0) with { Texto = "-" };
        if (previa.Valor <= 0) { Erros.Add("Informe o valor do contrato."); return; }
        if (previa.DiaVencimento is not (>= 1 and <= 31)) { Erros.Add("Informe o dia do vencimento (1 a 31)."); return; }
        var parcelas = RegrasEscritorio.ParcelasDoContrato(previa, PrazoParaParcelas, RegimeCompetencia);
        if (!await Contexto.ConfirmarAsync("Gerar parcelas do contrato", TextoConfirmacao(parcelas), "Gerar parcelas", "Cancelar")) return;
        if (string.IsNullOrWhiteSpace(Texto)) Texto = GeradorContratos.Gerar(await app.Escritorio().DadosEscritorioAsync(empresa), pessoa, previa);
        var g = await app.Escritorio().GravarContratoAsync(empresa, Montar(Selecionado?.C.Id ?? 0), usuario);
        if (!g.Sucesso) { MostrarResultado(g, ""); return; }
        await RecarregarMantendoFichaAsync(g.Valor);
        if (Selecionado?.C is not { } c) return;
        var r = await app.Escritorio().GerarParcelasContratoAsync(empresa, c.Id, RegimeCompetencia, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await AtualizarResumoParcelasAsync();
        Mensagem = $"Contrato nº {c.Numero} gravado: {r.Valor} parcela(s) lançada(s) em Financeiro › Honorários.";
    }, Permissao.EscritorioHonorarios);

    /// <summary>Estender parcelas: lança mais um prazo, a partir da competência seguinte à da última parcela, e estende a vigência.</summary>
    [RelayCommand]
    private Task EstenderParcelasAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Selecionado?.C is not { } c) { Erros.Add("Grave o contrato e gere as parcelas antes de estender."); return; }
        var ps = await app.Escritorio().ParcelasDoContratoAsync(empresa, c.Id, usuario);
        if (ps.Count == 0) { Erros.Add("O contrato ainda não tem parcelas: use Gerar parcelas do contrato."); return; }
        var proximas = RegrasEscritorio.ProximasParcelas(c with { PrazoMeses = PrazoParaParcelas }, ps[^1]);
        if (!await Contexto.ConfirmarAsync("Estender parcelas do contrato", TextoConfirmacao(proximas), "Estender", "Cancelar")) return;
        if (PrazoParaParcelas != c.PrazoMeses)
        {
            var g = await app.Escritorio().GravarContratoAsync(empresa, Montar(c.Id), usuario);
            if (!g.Sucesso) { MostrarResultado(g, ""); return; }
        }
        var r = await app.Escritorio().EstenderParcelasContratoAsync(empresa, c.Id, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        await RecarregarMantendoFichaAsync(c.Numero);
        Mensagem = $"{r.Valor} parcela(s) a mais lançada(s) em Financeiro › Honorários; a vigência foi estendida.";
    }, Permissao.EscritorioHonorarios);

    private static string TextoConfirmacao(IReadOnlyList<CobrancaHonorario> parcelas) => parcelas.Count == 1
        ? $"Lançar 1 cobrança de {Formato.Moeda(parcelas[0].Valor)} ({parcelas[0].Competencia:MM/yyyy}, vencimento {parcelas[0].Vencimento:dd/MM/yyyy}) em Financeiro › Honorários?"
        : $"Lançar {parcelas.Count} parcelas de {Formato.Moeda(parcelas[0].Valor)} (total {Formato.Moeda(parcelas.Sum(p => p.Valor))}), de {parcelas[0].Competencia:MM/yyyy} a "
          + $"{parcelas[^1].Competencia:MM/yyyy}, vencendo de {parcelas[0].Vencimento:dd/MM/yyyy} a {parcelas[^1].Vencimento:dd/MM/yyyy}, em Financeiro › Honorários?";

    /// <summary>Recarrega a lista e reabre na ficha o contrato de número <paramref name="numero"/> (sem fechar a janela).</summary>
    private async Task RecarregarMantendoFichaAsync(int numero)
    {
        Selecionado = null;
        await CarregarAsync();
        Selecionado = Lista.FirstOrDefault(l => l.C.Numero == numero);
        await AtualizarResumoParcelasAsync();
    }

    [RelayCommand]
    private Task GerarTextoAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (_pessoas.FirstOrDefault(p => p.Id == Parte?.Valor) is not { } pessoa) { Erros.Add(Modelo?.Valor == ModeloContrato.Fornecedor ? "Escolha o fornecedor." : "Escolha o contratante."); return; }
        var esc = await app.Escritorio().DadosEscritorioAsync(empresa);
        var c = Montar(Selecionado?.C.Id ?? 0, Selecionado?.C.Numero ?? 0) with { Texto = "-" };
        var erros = RegrasEscritorio.Validar(c);
        if (erros.Count > 0) { foreach (var e in erros) Erros.Add(e); return; }
        Texto = GeradorContratos.Gerar(esc, pessoa, c);
        Mensagem = "Texto gerado. Ajuste o que precisar e clique em Gravar.";
    }, Permissao.EscritorioHonorarios);

    [RelayCommand]
    private Task GravarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var r = await app.Escritorio().GravarContratoAsync(empresa, Montar(Selecionado?.C.Id ?? 0), usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        Selecionado = null;
        await CarregarAsync();
        Selecionado = Lista.FirstOrDefault(l => l.C.Numero == r.Valor);
        Mensagem = $"Contrato nº {r.Valor} gravado.";
        FichaAberta = false;
    }, Permissao.EscritorioHonorarios);

    /// <summary>Assina o PDF digitalmente com o certificado padrão do contador (ou do responsável), em Configurações › Certificados digitais.</summary>
    [ObservableProperty] private bool _assinarDigitalmente;

    private async Task<(ContratoEscritorio C, Vorticis.Application.Relatorios.DocumentoRelatorio Doc)?> DocumentoAsync(VorticisApp app, long empresa)
    {
        if (Selecionado?.C is not { } c) { Erros.Add("Grave o contrato e selecione-o na lista para exportar."); return null; }
        if (_pessoas.FirstOrDefault(p => p.Id == c.PessoaId) is not { } pessoa) return null;
        var esc = await app.Escritorio().DadosEscritorioAsync(empresa);
        return (c, GeradorContratos.Documento(esc, pessoa, c));
    }

    [RelayCommand]
    private Task PdfAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (await DocumentoAsync(app, empresa) is not var (c, doc)) return;
        Vorticis.Application.Relatorios.AssinaturaDigitalPdf? digital = null;
        if (AssinarDigitalmente)
        {
            var a = await CertificadosPadrao.ParaPdfAsync(Contexto, $"Contrato nº {c.Numero}");
            if (!a.Sucesso) { foreach (var e in a.Erros) Erros.Add(e); return; }
            digital = a.Valor;
        }
        var pdf = new GeradorPdf().Gerar(doc with { AssinaturaDigital = digital });
        Mensagem = (digital is null ? "PDF gerado: " : "PDF assinado digitalmente: ") + ArquivosGerados.Salvar($"contrato_{c.Numero}.pdf", pdf.Conteudo);
    }, Permissao.EscritorioHonorarios);

    [RelayCommand]
    private Task WordAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (await DocumentoAsync(app, empresa) is not var (c, doc)) return;
        Mensagem = "Word gerado: " + ArquivosGerados.Salvar($"contrato_{c.Numero}.docx", GeradorDocx.Gerar(doc));
    }, Permissao.EscritorioHonorarios);

    [RelayCommand]
    private Task ExcluirAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Selecionado?.C is not { } c) { Erros.Add("Selecione o contrato na lista."); return; }
        if (!await Contexto.ConfirmarAsync("Excluir contrato", $"Excluir o contrato nº {c.Numero}? Para guardar o histórico, prefira desmarcar Ativo.")) return;
        var r = await app.Escritorio().ExcluirContratoAsync(empresa, c.Id, usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        Selecionado = null;
        await CarregarAsync();
        Mensagem = "Contrato excluído.";
    }, Permissao.EscritorioHonorarios);
}

// ---------------------------------------------------------------------------------------------- relatórios

/// <summary>Linha de relatório do Escritório na grade (textos já formatados).</summary>
public sealed record LinhaRelatorioEscritorio(string[] V, bool Destaque)
{
    public string V0 => V.ElementAtOrDefault(0) ?? "";
    public string V1 => V.ElementAtOrDefault(1) ?? "";
    public string V2 => V.ElementAtOrDefault(2) ?? "";
    public string V3 => V.ElementAtOrDefault(3) ?? "";
    public string V4 => V.ElementAtOrDefault(4) ?? "";
    public string V5 => V.ElementAtOrDefault(5) ?? "";
    public string V6 => V.ElementAtOrDefault(6) ?? "";
    public string V7 => V.ElementAtOrDefault(7) ?? "";
    public string V8 => V.ElementAtOrDefault(8) ?? "";
}

/// <summary>Base dos relatórios do Escritório: a tabela exportável é mostrada na grade, com indicadores de resumo, e exportada em PDF, Excel e CSV.</summary>
public abstract partial class RelatorioEscritorioViewModel(IContexto contexto) : RelatorioViewModel(contexto)
{
    private TabelaRelatorio? _tabela;
    private string _parametros = "";

    public ObservableCollection<LinhaRelatorioEscritorio> Linhas { get; } = [];
    public ObservableCollection<IndicadorRelatorio> Indicadores { get; } = [];
    [ObservableProperty] private DateTime? _inicio = new DateTime(DateTime.Today.Year, 1, 1);
    [ObservableProperty] private DateTime? _fim = new DateTime(DateTime.Today.Year, 12, 31);
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemParametros))] private string _parametrosTela = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemRodape))] private string _rodapeTela = "";

    public abstract string Titulo { get; }
    public abstract string Subtitulo { get; }
    public abstract IReadOnlyList<ColunaRelatorio> ColunasPadrao { get; }
    public IReadOnlyList<ColunaRelatorio> ColunasAtuais => _tabela?.Colunas ?? ColunasPadrao;
    public virtual bool UsaDataInicial => true;
    public virtual bool MostraFiltroSituacao => false;
    public virtual string RotuloPeriodo => UsaDataInicial ? "Vencimento de" : "Validade até";
    public bool TemIndicadores => Indicadores.Count > 0;
    public bool TemParametros => !string.IsNullOrWhiteSpace(ParametrosTela);
    public bool TemRodape => !string.IsNullOrWhiteSpace(RodapeTela);
    protected override string TituloRelatorio => Titulo;
    protected override string Parametros => _parametros;
    protected override bool Paisagem => true;
    protected override IReadOnlyList<TabelaRelatorio> Tabelas() => _tabela is null ? [] : [_tabela];

    public event Action? TabelaAlterada;

    protected void Exibir(TabelaRelatorio t, string parametros, IReadOnlyList<IndicadorRelatorio>? indicadores = null)
    {
        (_tabela, _parametros, ParametrosTela, RodapeTela) = (t, parametros, parametros, t.Rodape ?? "");
        Indicadores.Clear();
        if (indicadores is not null) foreach (var ind in indicadores) Indicadores.Add(ind);
        OnPropertyChanged(nameof(TemIndicadores));
        Linhas.Clear();
        foreach (var l in t.Linhas)
            Linhas.Add(new LinhaRelatorioEscritorio(l.Valores.Select((v, i) => ExportacaoRelatorio.Texto(v, t.Colunas[i].Tipo)).ToArray(), l.Destaque));
        TemDados = true;
        AtualizarPermissoesExportacao();
        TabelaAlterada?.Invoke();
    }
}

/// <summary>Relatórios › Relatório de honorários: as cobranças do cliente escolhido no topo com vencimento no período (datas).</summary>
public sealed partial class RelHonorariosViewModel(IContexto contexto) : RelatorioEscritorioViewModel(contexto)
{
    public override string Titulo => TabelasEscritorio.TituloHonorarios;
    public override string Subtitulo => "Cobranças de honorários e serviços avulsos do cliente escolhido no topo, filtradas pela data de vencimento.";
    public override IReadOnlyList<ColunaRelatorio> ColunasPadrao => TabelasEscritorio.ColunasHonorarios;
    public override bool MostraFiltroSituacao => true;
    protected override string NomeArquivo => "relatorio_honorarios";

    public static IReadOnlyList<Opcao<FiltroSituacaoCobranca>> Situacoes { get; } = HonorariosViewModel.Situacoes;
    [ObservableProperty] private Opcao<FiltroSituacaoCobranca>? _situacao = Situacoes[0];

    [RelayCommand]
    private Task GerarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Contexto.ClienteEmFocoId is not { } cliente) { Erros.Add("Escolha o cliente no topo da tela (Cliente:)."); return; }
        var ini = Ext.Dia(Inicio);
        var fim = Ext.Dia(Fim);
        if (fim < ini) { Erros.Add("A data final não pode ser anterior à inicial."); return; }
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var todas = await app.Escritorio().ListarCobrancasAsync(empresa, null, false, usuario, vencimentoDe: ini, vencimentoAte: fim, pessoa: cliente);
        var cobrancas = todas.Where(c => Situacao?.Valor switch
        {
            FiltroSituacaoCobranca.EmAberto => c.Situacao == SituacaoCobranca.Aberta,
            FiltroSituacaoCobranca.Vencidas => c.Vencida(hoje),
            FiltroSituacaoCobranca.Recebidas => c.Situacao == SituacaoCobranca.Recebida,
            FiltroSituacaoCobranca.Canceladas => c.Situacao == SituacaoCobranca.Cancelada,
            _ => true,
        }).ToList();
        var validas = cobrancas.Where(c => c.Situacao != SituacaoCobranca.Cancelada).ToList();
        var faturado = validas.Sum(c => c.Valor);
        var recebido = cobrancas.Sum(c => c.ValorRecebido ?? 0m);
        var encargos = cobrancas.Sum(c => c.Encargos);
        var emAberto = validas.Where(c => c.Situacao == SituacaoCobranca.Aberta).Sum(c => c.Valor);
        var vencidas = cobrancas.Where(c => c.Vencida(hoje)).ToList();
        var vencido = vencidas.Sum(c => c.Valor);
        IndicadorRelatorio[] kpis =
        [
            new("Total faturado", $"R$ {Formato.Moeda(faturado)}", $"{validas.Count} cobrança(s) válida(s)"),
            new("Total recebido", $"R$ {Formato.Moeda(recebido)}", encargos > 0 ? $"Inclui R$ {Formato.Moeda(encargos)} de juros/multa" : $"{cobrancas.Count(c => c.Situacao == SituacaoCobranca.Recebida)} baixada(s)"),
            new("Em aberto", $"R$ {Formato.Moeda(emAberto)}", $"{validas.Count(c => c.Situacao == SituacaoCobranca.Aberta)} a receber", emAberto > 0),
            new("Em atraso", $"R$ {Formato.Moeda(vencido)}", vencidas.Count > 0 ? $"{vencidas.Count} título(s) vencido(s)" : "Nenhum título vencido", vencidas.Count > 0),
        ];
        var filtroSit = Situacao is { Valor: not FiltroSituacaoCobranca.Todas } s ? $" · situação: {s.Texto}" : "";
        Exibir(TabelasEscritorio.Honorarios(cobrancas, hoje),
               $"Cliente: {Contexto.ClienteEmFocoNome} · vencimento de {ini:dd/MM/yyyy} a {fim:dd/MM/yyyy}{filtroSit}", kpis);
        Mensagem = cobrancas.Count == 0 ? "Nenhuma cobrança do cliente para os filtros informados." : null;
    }, Permissao.EscritorioRelatorios);
}

/// <summary>Relatórios › Produtividade da equipe: tarefas do período por responsável (no prazo, com atraso, em aberto).</summary>
public sealed partial class RelProdutividadeViewModel(IContexto contexto) : RelatorioEscritorioViewModel(contexto)
{
    public override string Titulo => TabelasEscritorio.TituloProdutividade;
    public override string Subtitulo => "Tarefas de todos os clientes do escritório por responsável, com entregas no prazo, atrasos e pendências.";
    public override IReadOnlyList<ColunaRelatorio> ColunasPadrao => TabelasEscritorio.ColunasProdutividade;
    protected override string NomeArquivo => "produtividade_equipe";

    [RelayCommand]
    private Task GerarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var ini = Ext.Dia(Inicio);
        var fim = Ext.Dia(Fim);
        if (fim < ini) { Erros.Add("A data final não pode ser anterior à inicial."); return; }
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var tarefas = await app.Escritorio().ListarTarefasAsync(empresa, null, false, usuario);
        var doPeriodo = tarefas.Where(t => t.Vencimento >= ini && t.Vencimento <= fim && t.Situacao != SituacaoTarefa.Cancelada).ToList();
        var concl = doPeriodo.Where(t => t.Situacao == SituacaoTarefa.Concluida).ToList();
        var noPrazo = concl.Count(t => t.ConcluidaEm is { } c && DateOnly.FromDateTime(c.LocalDateTime) <= t.Vencimento);
        var comAtraso = concl.Count - noPrazo;
        var atrasadas = doPeriodo.Count(t => t.Atrasada(hoje));
        var aVencer = doPeriodo.Count - concl.Count - atrasadas;
        var pct = concl.Count == 0 ? 0m : Math.Round(noPrazo * 100m / concl.Count, 1);
        var resps = doPeriodo.Select(t => t.ResponsavelNome ?? "(sem responsável)").Distinct().Count();
        IndicadorRelatorio[] kpis =
        [
            new("Tarefas no período", doPeriodo.Count.ToString(), $"{resps} responsável(is)"),
            new("Concluídas no prazo", noPrazo.ToString(), $"{Formato.Num(pct)}% das concluídas"),
            new("Concluídas com atraso", comAtraso.ToString(), $"{concl.Count} concluída(s) ao todo", comAtraso > 0),
            new("Atrasadas em aberto", atrasadas.ToString(), $"{aVencer} ainda a vencer", atrasadas > 0),
        ];
        Exibir(TabelasEscritorio.Produtividade(tarefas, ini, fim, hoje), $"Vencimento de {ini:dd/MM/yyyy} a {fim:dd/MM/yyyy} · todos os clientes", kpis);
        Mensagem = doPeriodo.Count == 0 ? "Nenhuma tarefa com vencimento no período selecionado." : null;
    }, Permissao.EscritorioRelatorios);
}

/// <summary>Relatórios › Certificados digitais a vencer: validade até a data final (administrador).</summary>
public sealed partial class RelCertificadosViewModel : RelatorioEscritorioViewModel
{
    public RelCertificadosViewModel(IContexto contexto) : base(contexto) { Inicio = DateTime.Today; Fim = DateTime.Today.AddDays(60); }

    public override string Titulo => TabelasEscritorio.TituloCertificados;
    public override string Subtitulo => "Certificados digitais do escritório e dos clientes com validade até a data informada.";
    public override IReadOnlyList<ColunaRelatorio> ColunasPadrao => TabelasEscritorio.ColunasCertificados;
    public override bool UsaDataInicial => false;
    protected override string NomeArquivo => "certificados_a_vencer";

    [RelayCommand]
    private Task GerarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (Contexto.Sessao is not { } sessao) return;
        var r = await app.Certificados.ListarAsync(sessao);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        var empresas = (await app.Usuarios.EmpresasPermitidasAsync(sessao)).ToDictionary(e => e.Id, e => e.RazaoSocial);
        var ate = Ext.Dia(Fim);
        var agora = DateTimeOffset.Now;
        var filtrados = r.Valor.Where(c => DateOnly.FromDateTime(c.ValidoAte.LocalDateTime) <= ate).ToList();
        var vencidos = filtrados.Count(c => c.DiasParaVencer(agora) < 0);
        var ate30 = filtrados.Count(c => c.DiasParaVencer(agora) is >= 0 and <= 30);
        var apos30 = filtrados.Count - vencidos - ate30;
        IndicadorRelatorio[] kpis =
        [
            new("Certificados listados", filtrados.Count.ToString(), $"Validade até {ate:dd/MM/yyyy}"),
            new("Já vencidos", vencidos.ToString(), vencidos > 0 ? "Renovação imediata necessária" : "Nenhum vencido", vencidos > 0),
            new("Vencem em até 30 dias", ate30.ToString(), ate30 > 0 ? "Providenciar renovação" : "Nenhum nos próximos 30 dias", ate30 > 0),
            new("Vencem após 30 dias", apos30.ToString(), "Dentro do período consultado"),
        ];
        var t = TabelasEscritorio.CertificadosAVencer(r.Valor, empresas, ate, agora);
        Exibir(t, $"Validade até {ate:dd/MM/yyyy}", kpis);
        Mensagem = t.Linhas.Count == 0 ? $"Nenhum certificado vence até {ate:dd/MM/yyyy}." : null;
    }, Permissao.EscritorioRelatorios);
}

// ---------------------------------------------------------------------------------------------- parâmetros

/// <summary>Cadastros › Parâmetros (Escritório): atalhos para as configurações do módulo, que ficam nas próprias telas.</summary>
public sealed class ParametrosViewModelEscritorio(IContexto contexto) : ParametrosViewModel(contexto)
{
    public override string Titulo => "Parâmetros do Escritório";
    public override string Descricao => "O Escritório tem cadastros próprios, que não são compartilhados com os outros módulos. As configurações ficam nas telas abaixo.";
    protected override Permissao PermissaoGravar => Permissao.EscritorioHonorarios;

    protected override IReadOnlyList<GrupoParametros> MontarGrupos() =>
    [
        new("Clientes", "Cadastro dos clientes, com o honorário e os módulos na aba Contrato.", [], [Atalho("Abrir Clientes", EscritorioTelas.Clientes)]),
        new("Honorários", "Honorários com parcelas, cobranças avulsas e baixas (Financeiro › Honorários).", [], [Atalho("Abrir Honorários", EscritorioTelas.Honorarios)]),
        new("Contratos", "Contratos de prestação de serviços com os clientes.", [], [Atalho("Abrir Gerador de contratos", EscritorioTelas.Contratos)]),
        new("Tarefas", "Prazos, responsáveis e recorrência.", [], [Atalho("Abrir Tarefas e prazos", EscritorioTelas.Tarefas)]),
        new("Menus do programa", "Escolha os itens de menu que cada usuário vê (ou que o administrador esconde para todos).", [],
            [Atalho("Abrir Menus do programa", TelasComuns.Menus)]),
    ];

    protected override Task CarregarValoresAsync(VorticisApp app, long empresa, long usuario) => Task.CompletedTask;
    protected override Task GravarValoresAsync(VorticisApp app, long empresa, long usuario) => Task.CompletedTask;
}
