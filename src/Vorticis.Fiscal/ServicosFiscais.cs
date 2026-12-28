using System.Runtime.CompilerServices;
using Vorticis.Fiscal.Comum;
using Vorticis.Fiscal.Contabilizacao;
using Vorticis.Fiscal.Documentos;
using Vorticis.Fiscal.Duplicatas;
using Vorticis.Fiscal.Guias;
using Vorticis.Fiscal.Lucro;
using Vorticis.Fiscal.Produtos;
using Vorticis.Fiscal.Postgres;
using Vorticis.Fiscal.Retencoes;
using Vorticis.Fiscal.Simples;
using Vorticis.Fiscal.Sped;
using Vorticis.Fiscal.Sped.Importacao;
using Vorticis.Application.Sped.Importacao;
using Vorticis.Domain.Sped.Importacao;
using Vorticis.Infra;

namespace Vorticis.Fiscal;

/// <summary>
/// Composição dos serviços do módulo Fiscal sobre o mesmo banco e as mesmas permissões do <see cref="VorticisApp"/>
/// (raiz de composição do núcleo). Cada <see cref="VorticisApp"/> tem uma instância única, obtida por <see cref="De"/>.
/// </summary>
public sealed class ServicosFiscais
{
    private static readonly ConditionalWeakTable<VorticisApp, ServicosFiscais> Instancias = new();

    public static ServicosFiscais De(VorticisApp app) => Instancias.GetValue(app, a => new ServicosFiscais(a));

    private ServicosFiscais(VorticisApp app)
    {
        var ds = app.DataSource;
        var autorizador = app.Autorizador;
        var repoDocumentos = new RepositorioDocumentos(ds);
        var repoContabilizacao = new RepositorioContabilizacao(ds);
        var repoSimples = new RepositorioSimples(ds);
        var repoLucro = new RepositorioLucro(ds);
        var repoRetencoes = new RepositorioRetencoes(ds);
        var repoDuplicatas = new RepositorioDuplicatas(ds);
        Parametros = new ParametrosFiscaisPostgres(ds);
        Documentos = new ServicoDocumentosFiscais(repoDocumentos, autorizador);
        Digitacao = new ServicoDigitacaoFiscal(new RepositorioDigitacao(ds), repoDocumentos, autorizador);
        ParticipantesNota = new ServicoParticipanteNota(app);
        var repoProdutos = new RepositorioProdutos(ds);
        Produtos = new ServicoProdutos(repoProdutos, autorizador);
        ConferenciaTributacao = new Relatorios.ServicoConferenciaTributacao(repoDocumentos, repoProdutos, autorizador);
        var repoRegras = new RepositorioRegrasFiscais(ds);
        Regras = new Regras.ServicoRegrasFiscais(repoRegras, autorizador);
        Difal = new Relatorios.ServicoDifal(repoDocumentos, repoRegras, autorizador);
        Contabilizacao = new ServicoContabilizacaoFiscal(repoContabilizacao, repoDocumentos, app.Lancamentos, autorizador, repoDuplicatas, app.Pendencias);
        Duplicatas = new ServicoDuplicatas(repoDuplicatas, app.Lancamentos, app.Conciliacao, autorizador, app.Pendencias);
        app.Pendencias.RegistrarProcessador(Contabilizacao.ProcessadorPendencias);
        app.Pendencias.RegistrarProcessador(Duplicatas.ProcessadorPendencias);
        Opcao = new Reforma.ServicoOpcaoIbsCbs(ds, Parametros, autorizador);
        Simples = new ServicoSimplesNacional(repoSimples, repoDocumentos, Parametros, autorizador, Opcao);
        Retencoes = new ServicoRetencoes(repoRetencoes, repoDocumentos, Parametros, autorizador);
        Lucro = new ServicoLucro(repoLucro, repoDocumentos, repoRetencoes, Parametros, autorizador);
        Reforma = new Reforma.ServicoReformaTributaria(ds, Parametros, autorizador, Opcao);
        var repoGuias = new RepositorioGuias(ds);
        Guias = new ServicoGuias(repoGuias, repoSimples, repoLucro, repoRetencoes, Retencoes, autorizador, Reforma.ListarEncerradasAsync);
        ImportacaoChave = new Sefaz.ServicoImportacaoChave(ds, Documentos, autorizador);
        Efd = new ServicoEfd(new RepositorioEfd(ds), autorizador, app.AssinadorSped);
        Fechamento = new Fechamento.ServicoFechamentoFiscal(ds, autorizador);
        NotasPorCentro = new ServicoNotasPorCentro(ds, autorizador);
        Classificacoes = new Reforma.ServicoClassificacaoTributaria(ds, Parametros, autorizador);
        Tabelas = new ServicoTabelasFiscais(Parametros);
        SimplesReforma = new Reforma.ServicoSimplesReforma(Simples, Reforma, repoSimples, repoDocumentos, Parametros, autorizador, Opcao);
        DctfWeb = new Dctf.ServicoDctfWeb(ds, repoGuias, Fechamento, autorizador);
        ReinfLucros = new Reinf.ServicoReinfLucros(ds, autorizador);
        OutrosLancamentosEfd = new ServicoOutrosLancamentosEfd(ds, autorizador);
        Planejamento = new Planejamento.ServicoPlanejamento(ds, repoSimples, Parametros, autorizador);
        var repoImportacaoEfd = new RepositorioImportacaoEfd(ds);
        ImportacaoEfdIcms = new ServicoImportacaoEfd(TipoArquivoSped.EfdIcmsIpi, repoImportacaoEfd, app.HistoricoImportacaoSped, autorizador);
        ImportacaoEfdContribuicoes = new ServicoImportacaoEfd(TipoArquivoSped.EfdContribuicoes, repoImportacaoEfd, app.HistoricoImportacaoSped, autorizador);
        Provisoes = new ServicoProvisoes(new RepositorioProvisoes(ds), repoContabilizacao, repoSimples, repoLucro, app.Lancamentos, autorizador);
        Reforma.ContabilizarCompensacao = Provisoes.ContabilizarCompensacaoReformaAsync;
        var repoProvisoes = new RepositorioProvisoes(ds);
        Contabilizacao.ContasReformaDoAno = async (empresa, ano, ct) =>
        {
            if ((await Reforma.AliquotasDoAnoAsync(ano, ct)) is not { Contabiliza: true }) return null;
            var contas = (await repoProvisoes.ListarContasAsync(empresa, ct)).ToDictionary(c => c.Tributo);
            string? D(string t) => contas.GetValueOrDefault(t)?.ContaDespesa;
            string? P(string t) => contas.GetValueOrDefault(t)?.ContaPassivo;
            return new Contabilizacao.ContasReforma(D("IBS"), P("IBS"), D("CBS"), P("CBS"), D("IS"), P("IS"));
        };
        IntegracaoGerencial = new Integracao.ServicoIntegracaoGerencial(app, this);
    }

    public IParametrosFiscais Parametros { get; }
    public ServicoDocumentosFiscais Documentos { get; }
    public ServicoDigitacaoFiscal Digitacao { get; }
    public ServicoParticipanteNota ParticipantesNota { get; }
    public ServicoProdutos Produtos { get; }
    public Regras.ServicoRegrasFiscais Regras { get; }
    public ServicoContabilizacaoFiscal Contabilizacao { get; }
    public ServicoDuplicatas Duplicatas { get; }
    public ServicoSimplesNacional Simples { get; }
    /// <summary>Opção do Simples Nacional pelo IBS/CBS por semestre (dentro do DAS ou regime regular).</summary>
    public Reforma.ServicoOpcaoIbsCbs Opcao { get; }
    public ServicoLucro Lucro { get; }
    public ServicoRetencoes Retencoes { get; }
    public ServicoGuias Guias { get; }
    public ServicoProvisoes Provisoes { get; }
    public Planejamento.ServicoPlanejamento Planejamento { get; }
    public Fechamento.ServicoFechamentoFiscal Fechamento { get; }
    public ServicoNotasPorCentro NotasPorCentro { get; }
    public Reforma.ServicoReformaTributaria Reforma { get; }
    public Reforma.ServicoClassificacaoTributaria Classificacoes { get; }
    public Relatorios.ServicoConferenciaTributacao ConferenciaTributacao { get; }
    public Relatorios.ServicoDifal Difal { get; }
    public ServicoTabelasFiscais Tabelas { get; }
    public Reforma.ServicoSimplesReforma SimplesReforma { get; }
    public Dctf.ServicoDctfWeb DctfWeb { get; }
    public Reinf.ServicoReinfLucros ReinfLucros { get; }
    public ServicoOutrosLancamentosEfd OutrosLancamentosEfd { get; }
    public ServicoEfd Efd { get; }
    /// <summary>Integrações › Importar › Arquivo SPED – EFD ICMS/IPI.</summary>
    public ServicoImportacaoEfd ImportacaoEfdIcms { get; }
    /// <summary>Integrações › Importar › Arquivo SPED – EFD-Contribuições.</summary>
    public ServicoImportacaoEfd ImportacaoEfdContribuicoes { get; }
    public Sefaz.ServicoImportacaoChave ImportacaoChave { get; }
    /// <summary>Integrações › Exportar / Importar pacote do Vorticis Gerencial.</summary>
    public Integracao.ServicoIntegracaoGerencial IntegracaoGerencial { get; }
}

public static class VorticisAppFiscalExtensions
{
    /// <summary>Serviços do módulo Fiscal para esta aplicação (<c>app.Fiscal().Documentos</c>).</summary>
    public static ServicosFiscais Fiscal(this VorticisApp app) => ServicosFiscais.De(app);
}
