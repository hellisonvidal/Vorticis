using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorticis.Application.Sistema;
using Vorticis.Desktop.Comum.ViewModels;
using Vorticis.Domain.Seguranca;
using Vorticis.Folha.Esocial;
using Vorticis.Folha.Regras;
using Vorticis.Folha.Servicos;

namespace Vorticis.Folha.Desktop.ViewModels;

/// <summary>Etapa do assistente na tela: ícone e cor da situação.</summary>
public sealed class EtapaEsocialLinha(EtapaEsocial e)
{
    private static readonly IBrush Verde = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#16A34A"));
    private static readonly IBrush Amarelo = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#D97706"));
    private static readonly IBrush Vermelho = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#DC2626"));

    public EtapaEsocial E { get; } = e;
    public string Titulo => E.Titulo;
    public string Icone => E.Situacao switch { SituacaoEtapaEsocial.Pronta => "✔", SituacaoEtapaEsocial.Atencao => "!", _ => "✖" };
    public string TextoSituacao => E.Situacao switch { SituacaoEtapaEsocial.Pronta => "Pronta", SituacaoEtapaEsocial.Atencao => "Atenção", _ => "Pendente" };
    public IBrush Cor => E.Situacao switch { SituacaoEtapaEsocial.Pronta => Verde, SituacaoEtapaEsocial.Atencao => Amarelo, _ => Vermelho };
}

/// <summary>
/// Obrigações › eSocial › Assistente de geração e envio: confere, etapa por etapa, o que falta para gerar e transmitir os eventos
/// da competência (empregador, responsável, ambiente, rubricas, lotações, trabalhadores, folha e certificado digital), inclui
/// opção de Simples Nacional Serviços (Anexo III com 28% Fator R × Anexo V) com cálculo automático de pró-labore e permite
/// gerar e enviar os eventos diretamente.
/// </summary>
public partial class AssistenteEsocialViewModel(IContexto contexto) : ModuloViewModel(contexto)
{
    public ObservableCollection<EtapaEsocialLinha> Etapas { get; } = [];

    [ObservableProperty] private DateTime? _competencia = FolhaExtensoes.Mes(contexto.PeriodoTrabalho);
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TemSelecionada), nameof(Pendencias), nameof(PodeCorrigir), nameof(TextoCorrigir), nameof(EhUltima))]
    private EtapaEsocialLinha? _selecionada;
    [ObservableProperty] private string _resumo = "Clique em Verificar para conferir a empresa etapa por etapa.";

    // Simples Nacional — Serviços (Fator R 28% Anexo III × Anexo V)
    [ObservableProperty] private bool _simplesAnexoIII = true;
    [ObservableProperty] private bool _simplesAnexoV;
    [ObservableProperty] private decimal? _faturamentoMes;
    [ObservableProperty] private decimal? _rbt12;
    [ObservableProperty] private decimal? _folha11Meses;
    [ObservableProperty] private decimal? _aliquotaAnexoIII = 6m;
    [ObservableProperty] private decimal? _aliquotaAnexoV = 15.5m;
    [ObservableProperty] private string _resumoFatorR = "Informe o faturamento do mês e clique em Calcular comparativo (Anexo III 28% × Anexo V).";
    private ResultadoFatorR? _ultimoFatorR;

    partial void OnSimplesAnexoIIIChanged(bool value) { _ultimoFatorR = null; if (value) SimplesAnexoV = false; }
    partial void OnSimplesAnexoVChanged(bool value) { _ultimoFatorR = null; if (value) SimplesAnexoIII = false; }
    partial void OnFaturamentoMesChanged(decimal? value) => _ultimoFatorR = null;
    partial void OnRbt12Changed(decimal? value) => _ultimoFatorR = null;
    partial void OnFolha11MesesChanged(decimal? value) => _ultimoFatorR = null;
    partial void OnAliquotaAnexoIIIChanged(decimal? value) => _ultimoFatorR = null;
    partial void OnAliquotaAnexoVChanged(decimal? value) => _ultimoFatorR = null;

    public bool TemSelecionada => Selecionada is not null;
    public IReadOnlyList<string> Pendencias => Selecionada?.E.Pendencias ?? [];
    public bool PodeCorrigir => Selecionada?.E.Destino is { } d && d != DestinoEtapaEsocial.Nenhum;
    public string TextoCorrigir => Selecionada?.E.TextoDestino ?? "";
    public bool EhUltima => Selecionada is not null && Etapas.IndexOf(Selecionada) == Etapas.Count - 1;
    public bool PodeUsar => Contexto.Pode(Permissao.FolhaESocial);
    public void AtualizarPermissoes() => OnPropertyChanged(nameof(PodeUsar));

    partial void OnCompetenciaChanged(DateTime? value) { _ultimoFatorR = null; _ = CarregarAsync(); }

    public Task CarregarAsync() => VerificarAsync();

    [RelayCommand]
    private async Task VerificarAsync()
    {
        if (Contexto.App is not { } app || Contexto.EmpresaId is not { } empresa || Contexto.Sessao is not { } sessao) return;
        var g = NovaGeracao();
        var etapas = (await app.Folha().AssistenteEsocial.DiagnosticarAsync(empresa, FolhaExtensoes.InicioMes(Competencia), sessao.Id)).ToList();
        if (etapas.Count > 1)
        {
            var cfg = await app.Folha().Cadastros.ObterConfiguracaoAsync(empresa, sessao.Id);
            etapas.Insert(etapas.Count - 1, await EtapaCertificadoAsync(app, sessao, empresa, cfg.TransmissorEsocial));
        }
        if (!EhAtual(g)) return;
        var indice = Selecionada is null ? -1 : Etapas.IndexOf(Selecionada);
        Etapas.Clear();
        foreach (var e in etapas) Etapas.Add(new EtapaEsocialLinha(e));
        Selecionada = indice >= 0 && indice < Etapas.Count ? Etapas[indice] : Etapas.FirstOrDefault(e => e.E.Situacao != SituacaoEtapaEsocial.Pronta) ?? Etapas.FirstOrDefault();
        var prontas = Etapas.Count(e => e.E.Situacao == SituacaoEtapaEsocial.Pronta);
        var pendentes = Etapas.Count(e => e.E.Situacao == SituacaoEtapaEsocial.Pendente);
        Resumo = pendentes == 0
            ? $"{prontas} de {Etapas.Count} etapas prontas{(prontas < Etapas.Count ? " (confira os avisos)" : "")}. Pode gerar e transmitir os eventos de {Competencia:MM/yyyy}."
            : $"{prontas} de {Etapas.Count} etapas prontas; {pendentes} com pendência. Corrija na ordem e clique em Verificar de novo.";
    }

    /// <summary>Etapa 8: certificado digital padrão de quem transmite (administrador; Configurações › Certificados digitais).</summary>
    private static async Task<EtapaEsocial> EtapaCertificadoAsync(Vorticis.Infra.VorticisApp app, SessaoUsuario sessao, long empresa, string transmissor)
    {
        const string titulo = "8. Certificado digital";
        const string explicacao = "Os eventos são assinados com certificado ICP-Brasil (A1 ou A3) de quem transmite: e-CNPJ do empregador, ou e-CPF/e-CNPJ do procurador ou do escritório contábil.";
        var papel = transmissor switch { "PROCURADOR" => PapelAssinatura.Procurador, "CONTADOR" => PapelAssinatura.Contador, _ => PapelAssinatura.Responsavel };
        if (!sessao.Administrador)
            return new EtapaEsocial(titulo, explicacao, SituacaoEtapaEsocial.Atencao, ["Só o administrador confere e usa os certificados digitais."], DestinoEtapaEsocial.Nenhum, null);
        var r = await app.Certificados.ObterPadraoAsync(sessao, papel, empresa);
        var nome = papel switch { PapelAssinatura.Procurador => "do procurador", PapelAssinatura.Contador => "do contador", _ => "do empregador (responsável)" };
        if (!r.Sucesso) return new EtapaEsocial(titulo, explicacao, SituacaoEtapaEsocial.Pendente, r.Erros, DestinoEtapaEsocial.Certificados, "Abrir Certificados digitais");
        if (r.Valor is not { } c)
            return new EtapaEsocial(titulo, explicacao, SituacaoEtapaEsocial.Pendente, [$"Não há certificado padrão {nome}. Cadastre o certificado e marque-o como padrão."],
                                    DestinoEtapaEsocial.Certificados, "Abrir Certificados digitais");
        var vencido = c.ValidoAte < DateTimeOffset.Now;
        return new EtapaEsocial(titulo, explicacao, vencido ? SituacaoEtapaEsocial.Pendente : SituacaoEtapaEsocial.Pronta,
                                [vencido ? $"O certificado padrão {nome} ({c.Descricao}) está vencido." : $"Certificado padrão {nome}: {c.Descricao} (válido até {c.ValidoAte:dd/MM/yyyy})."],
                                DestinoEtapaEsocial.Certificados, "Abrir Certificados digitais");
    }

    [RelayCommand]
    private void Anterior()
    {
        if (Selecionada is not null && Etapas.IndexOf(Selecionada) is > 0 and var i) Selecionada = Etapas[i - 1];
    }

    [RelayCommand]
    private void Proxima()
    {
        if (Selecionada is not null && Etapas.IndexOf(Selecionada) is var i && i < Etapas.Count - 1) Selecionada = Etapas[i + 1];
    }

    /// <summary>Abre a tela onde a pendência da etapa se corrige.</summary>
    [RelayCommand]
    private void Corrigir()
    {
        var tela = Selecionada?.E.Destino switch
        {
            DestinoEtapaEsocial.Empresas => TelasComuns.Empresas,
            DestinoEtapaEsocial.ParametrosFolha => FolhaTelas.Parametros,
            DestinoEtapaEsocial.ParametrosModulo => TelasComuns.Parametros,
            DestinoEtapaEsocial.Rubricas => FolhaTelas.Rubricas,
            DestinoEtapaEsocial.Departamentos => FolhaTelas.Departamentos,
            DestinoEtapaEsocial.Funcionarios => FolhaTelas.Funcionarios,
            DestinoEtapaEsocial.FolhaMensal => FolhaTelas.FolhaMensal,
            DestinoEtapaEsocial.Certificados => TelasComuns.Certificados,
            DestinoEtapaEsocial.Geracao => FolhaTelas.ESocial,
            DestinoEtapaEsocial.Transmissao => FolhaTelas.Transmissao,
            _ => null,
        };
        if (tela is not null) Contexto.AbrirTela(tela);
    }

    private async Task<ResultadoFatorR?> CalcularFatorRInternoAsync(Vorticis.Infra.VorticisApp app, long empresa, long usuario, DateOnly comp)
    {
        var fat = FaturamentoMes ?? 0m;
        if (fat <= 0m) { Erros.Add("Informe o faturamento do mês (maior que zero) para calcular o Fator R."); return null; }
        var legais = await app.Folha().Cadastros.ListarTabelasLegaisAsync(empresa, usuario);
        var tabelas = TabelasLegais.Em(comp, legais);
        var pProLabore = ParametrosProLabore.Em(comp, legais);
        var calculosFolha = await app.Folha().Folha.ListarCalculosAsync(empresa, comp, null, usuario);
        var folhaAtualMes = calculosFolha.Sum(c => c.TotalProventos);
        var socios = await app.Folha().ProLabore.ListarAsync(empresa, usuario);
        var socioRef = socios.FirstOrDefault(s => s.Retira) ?? socios.FirstOrDefault();
        var opcao = SimplesAnexoV ? OpcaoAnexoSimplesServicos.AnexoV : OpcaoAnexoSimplesServicos.AnexoIII_FatorR;

        var entrada = new EntradaFatorR(fat, Rbt12 ?? 0m, folhaAtualMes, Folha11Meses ?? 0m, opcao,
            AliquotaAnexoIII ?? 6m, AliquotaAnexoV ?? 15.5m,
            socioRef?.InssOutrasFontes ?? 0m, socioRef?.DependentesIrrf ?? 0);
        _ultimoFatorR = CalculadoraFatorR.Calcular(entrada, tabelas, pProLabore);
        ResumoFatorR = _ultimoFatorR.Resumo;
        return _ultimoFatorR;
    }

    /// <summary>Calcula o comparativo Anexo III (Fator R 28% sobre faturamento) × Anexo V para empresas de serviços do Simples Nacional.</summary>
    [RelayCommand]
    private Task CalcularFatorRAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (await CalcularFatorRInternoAsync(app, empresa, usuario, FolhaExtensoes.InicioMes(Competencia)) is { } res)
            Mensagem = res.Resumo;
    }, Permissao.FolhaESocial);

    /// <summary>
    /// Simples Nacional (Serviços): aplica a opção escolhida (Anexo III com 28% ou Anexo V), calcula o pró-labore quando
    /// necessário para atingir 28%, gera todos os eventos do eSocial da competência e envia automaticamente.
    /// </summary>
    [RelayCommand]
    private Task AplicarFatorRGerarEnviarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var comp = FolhaExtensoes.InicioMes(Competencia);
        var fatorR = await CalcularFatorRInternoAsync(app, empresa, usuario, comp);
        if (fatorR is null) return;
        var detalhes = new List<string>();

        if (fatorR.Opcao == OpcaoAnexoSimplesServicos.AnexoIII_FatorR && fatorR.ProLaboreSugeridoMes > 0)
        {
            var socios = await app.Folha().ProLabore.ListarAsync(empresa, usuario);
            var socio = socios.FirstOrDefault(s => s.Retira) ?? socios.FirstOrDefault();
            if (socio is null)
            {
                Erros.Add("Cadastre ao menos um sócio em Cadastros › Empresas (aba Sócios) para lançar o pró-labore de 28% automaticamente.");
                return;
            }
            var fim = socio.Fim is { } f && f < comp ? (DateOnly?)null : socio.Fim;
            var grav = await app.Folha().ProLabore.GravarAsync(empresa, socio with { Retira = true, Valor = fatorR.ProLaboreSugeridoMes, Inicio = socio.Inicio ?? comp, Fim = fim }, usuario);
            if (!grav.Sucesso) { MostrarResultado(grav, ""); return; }
            var calc = await app.Folha().ProLabore.CalcularAsync(empresa, comp, usuario);
            if (!calc.Sucesso) { MostrarResultado(calc, ""); return; }
            detalhes.Add($"Pró-labore ajustado para {Vorticis.Domain.Comum.Formato.Moeda(fatorR.ProLaboreSugeridoMes)} ({socio.Nome}) e calculado");
        }
        else if (fatorR.Opcao == OpcaoAnexoSimplesServicos.AnexoV)
        {
            detalhes.Add("Opção Anexo V (sem exigência de 28% de folha)");
        }

        await GerarEEnviarInternoAsync(app, empresa, usuario, comp, detalhes);
    }, Permissao.FolhaESocial);

    /// <summary>Última etapa: gera todos os eventos da competência (os já enviados não são regerados).</summary>
    [RelayCommand]
    private Task GerarEventosAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var r = await app.Folha().ESocial.GerarAsync(empresa, FolhaExtensoes.InicioMes(Competencia), [.. EventosEsocial.Todos.Select(t => t.Tipo)], usuario);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }
        foreach (var a in r.Valor.Avisos) Erros.Add(a);
        await VerificarAsync();
        Mensagem = $"{r.Valor.Gerados} evento(s) gerado(s)" + (r.Valor.Ignorados > 0 ? $"; {r.Valor.Ignorados} já enviado(s) mantido(s)" : "") +
                   ". Agora use Gerar e enviar agora ou Abrir Transmissão.";
    }, Permissao.FolhaESocial);

    /// <summary>Gera todos os eventos da competência e transmite automaticamente usando o certificado padrão configurado.</summary>
    [RelayCommand]
    private Task GerarEEnviarEventosAsync() => ExecutarAsync(async (app, empresa, usuario) =>
        await GerarEEnviarInternoAsync(app, empresa, usuario, FolhaExtensoes.InicioMes(Competencia), []), Permissao.FolhaESocial);

    private async Task GerarEEnviarInternoAsync(Vorticis.Infra.VorticisApp app, long empresa, long usuario, DateOnly comp, List<string> prefixos)
    {
        var ger = await app.Folha().ESocial.GerarAsync(empresa, comp, [.. EventosEsocial.Todos.Select(t => t.Tipo)], usuario);
        if (!ger.Sucesso) { MostrarResultado(ger, ""); return; }
        foreach (var a in ger.Valor.Avisos) Erros.Add(a);
        prefixos.Add($"{ger.Valor.Gerados} evento(s) gerado(s)");

        var pendentes = (await app.Folha().ESocial.ListarAsync(empresa, comp, usuario))
            .Where(e => e.Status is "GERADO" or "ASSINADO" or "EXPORTADO" || (e.Status == "ERRO" && e.CodigoResposta is null))
            .Select(e => e.Id).ToList();

        if (pendentes.Count == 0)
        {
            await VerificarAsync();
            Mensagem = string.Join(" · ", prefixos) + ". Nenhum evento pendente de transmissão.";
            return;
        }

        var cfg = await app.Folha().Cadastros.ObterConfiguracaoAsync(empresa, usuario);
        var papelAssinatura = cfg.TransmissorEsocial switch { "PROCURADOR" => PapelAssinatura.Procurador, "CONTADOR" => PapelAssinatura.Contador, _ => PapelAssinatura.Responsavel };
        var papelTransmissor = cfg.TransmissorEsocial switch { "PROCURADOR" => PapelTransmissor.Procurador, "CONTADOR" => PapelTransmissor.Contador, _ => PapelTransmissor.Empregador };
        var ambiente = cfg.AmbienteEsocial == 1 ? AmbienteEsocial.Producao : AmbienteEsocial.ProducaoRestrita;

        if (ambiente == AmbienteEsocial.Producao
            && !await Contexto.ConfirmarAsync("Enviar ao eSocial em PRODUÇÃO",
                $"Serão assinados e enviados {pendentes.Count} evento(s) de {comp:MM/yyyy} ao ambiente de PRODUÇÃO (envio oficial com efeito legal). Continuar?",
                "Enviar em Produção", "Cancelar"))
        {
            await VerificarAsync();
            Mensagem = string.Join(" · ", prefixos) + ". Transmissão em Produção cancelada.";
            return;
        }

        var cert = await CertificadosPadrao.AbrirParaEsocialAsync(Contexto, papelAssinatura);
        if (!cert.Sucesso)
        {
            await VerificarAsync();
            foreach (var e in cert.Erros) Erros.Add(e);
            Mensagem = string.Join(" · ", prefixos) + ". Eventos prontos, mas não foi possível abrir o certificado para envio automático (use Abrir Transmissão).";
            return;
        }

        using var certificado = cert.Valor;
        var envio = await app.Folha().Transmissao.AssinarEEnviarAsync(empresa, comp, pendentes, ambiente, papelTransmissor, certificado, usuario, ambiente == AmbienteEsocial.Producao);
        if (!envio.Sucesso) { MostrarResultado(envio, ""); await VerificarAsync(); return; }
        foreach (var a in envio.Valor.Avisos) Erros.Add(a);
        await VerificarAsync();
        Mensagem = string.Join(" · ", prefixos) + $" · {envio.Valor.Assinados} assinado(s) e {envio.Valor.Enviados} enviado(s) em {envio.Valor.Lotes} lote(s) ({(ambiente == AmbienteEsocial.Producao ? "Produção" : "Produção restrita")}).";
    }

    [RelayCommand]
    private void AbrirTransmissao() => Contexto.AbrirTela(FolhaTelas.Transmissao);
}
