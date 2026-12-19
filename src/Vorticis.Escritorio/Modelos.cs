namespace Vorticis.Escritorio;

public enum SituacaoTarefa { Pendente, Andamento, Concluida, Cancelada }
public enum Recorrencia { Nenhuma, Mensal, Anual }
public enum SituacaoCobranca { Aberta, Recebida, Cancelada }
public enum TipoProtocolo { Entrega, Recebimento }

/// <summary>Periodicidade do honorário do cliente (aba Contrato): Especial não gera cobrança sozinha (é lançada no Financeiro).</summary>
public enum PeriodicidadeHonorario { Mensal, Anual, Especial }

/// <summary>Honorário (do contrato ou lançado com parcelas) ou cobrança avulsa (serviço extra).</summary>
public enum TipoCobranca { Honorario, Avulsa }

/// <summary>Intervalo entre as parcelas lançadas em Financeiro › Honorários (em meses; Única = uma parcela só).</summary>
public enum FrequenciaParcelas { Unica = 0, Mensal = 1, Bimestral = 2, Trimestral = 3, Semestral = 6, Anual = 12 }

/// <summary>
/// Cliente e/ou fornecedor do escritório (cadastro próprio do módulo). O cliente tem os dados do cadastro de empresas (preenchidos pela
/// consulta do CNPJ) e os <see cref="Modulos"/> do contrato: com algum módulo marcado, a empresa é cadastrada (ou atualizada) nos demais
/// módulos e fica vinculada em <see cref="EmpresaVinculadaId"/>.
/// </summary>
public sealed record PessoaEscritorio(long Id, int Codigo, bool Cliente, bool Fornecedor, string Nome, string? Documento, string? Regime = null,
                                      string? Contato = null, string? Email = null, string? Telefone = null, string? Endereco = null, string? Municipio = null,
                                      string? Uf = null, bool Ativo = true, string? Observacao = null, string? NomeFantasia = null, string? NaturezaJuridica = null,
                                      string? Cnae = null, string? InscricaoEstadual = null, DateOnly? InicioAtividades = null, string? Cep = null,
                                      string? Logradouro = null, string? Numero = null, string? Complemento = null, string? Bairro = null,
                                      string? CodMunicipioIbge = null, long? EmpresaVinculadaId = null,
                                      Vorticis.Application.Cadastros.ModulosEmpresa Modulos = Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum)
{
    public string Papel => (Cliente, Fornecedor) switch { (true, true) => "Cliente e fornecedor", (true, _) => "Cliente", _ => "Fornecedor" };
    public string DocumentoFormatado => Documento switch
    {
        { Length: 14 } d => Vorticis.Domain.Cadastros.Cnpj.Formatar(d),
        { Length: 11 } d => Vorticis.Domain.Cadastros.Cpf.Formatar(d),
        _ => "",
    };
}

public sealed record Tarefa(long Id, long EmpresaId, long? PessoaId, string Titulo, string? Descricao, DateOnly Vencimento, long? ResponsavelId, int Prioridade,
                            SituacaoTarefa Situacao, Recorrencia Recorrencia, string? PessoaNome = null, string? ResponsavelNome = null,
                            DateTimeOffset? ConcluidaEm = null)
{
    public bool Atrasada(DateOnly hoje) => Situacao is SituacaoTarefa.Pendente or SituacaoTarefa.Andamento && Vencimento < hoje;
}

public sealed record ContratoHonorario(long Id, long PessoaId, decimal Valor, int DiaVencimento, DateOnly Inicio, DateOnly? Fim, string IndiceReajuste,
                                       string? Observacao, string? PessoaNome = null, PeriodicidadeHonorario Periodicidade = PeriodicidadeHonorario.Mensal);

public sealed record CobrancaHonorario(long Id, long PessoaId, DateOnly Competencia, decimal Valor, DateOnly Vencimento, SituacaoCobranca Situacao,
                                       DateOnly? RecebidoEm, decimal? ValorRecebido, string? PessoaNome = null, TipoCobranca Tipo = TipoCobranca.Honorario,
                                       string? Descricao = null, int? Parcela = null, int? Parcelas = null, string? ObservacaoBaixa = null, long? ContratoId = null,
                                       decimal Juros = 0m, decimal Multa = 0m)
{
    public string ParcelaTexto => Parcela is { } n && Parcelas is { } t ? $"{n}/{t}" : "";
    public decimal Encargos => Juros + Multa;
    public bool Vencida(DateOnly hoje) => Situacao == SituacaoCobranca.Aberta && Vencimento < hoje;
}

public sealed record Protocolo(long Id, long EmpresaId, long? PessoaId, int Numero, DateOnly Data, TipoProtocolo Tipo, string Documento, string? Descricao, string Pessoa,
                               string? UsuarioNome = null, string? ClienteNome = null);

/// <summary>Linha da carteira de clientes do escritório (cadastro próprio do módulo).</summary>
public sealed record ClienteEscritorio(long PessoaId, int Codigo, string Nome, string? Documento, string? Regime, int TarefasPendentes, int TarefasAtrasadas,
                                       decimal HonorarioMensal, decimal HonorariosEmAberto, string? Contato);

public enum ModeloContrato { Cliente, Fornecedor }
public enum Periodicidade { Mensal, Anual, Unico }

/// <summary>Contrato gerado pelo escritório para um cliente (prestação de serviços contábeis) ou um fornecedor.</summary>
public sealed record ContratoEscritorio(long Id, int Numero, long PessoaId, ModeloContrato Modelo, string Objeto, decimal Valor, Periodicidade Periodicidade,
                                        int? DiaVencimento, DateOnly Inicio, DateOnly? Fim, string IndiceReajuste, string? Foro, string Texto, bool Ativo = true,
                                        string? PessoaNome = null, int PrazoMeses = 12, bool RenovacaoAutomatica = false);

/// <summary>Dados do escritório (a empresa ativa no módulo) que entram no contrato.</summary>
public sealed record DadosEscritorio(string RazaoSocial, string Cnpj, string? Endereco, string? Municipio, string? Uf);

/// <summary>
/// Gerador de contratos: monta o texto (cláusulas numeradas) a partir do modelo — prestação de serviços contábeis ao cliente ou
/// fornecimento ao escritório —, dos dados das partes e das condições. O texto gerado pode ser ajustado antes de gravar.
/// </summary>
public static class GeradorContratos
{
    public static string ObjetoPadrao(ModeloContrato m) => m == ModeloContrato.Cliente
        ? "Prestação de serviços de contabilidade: escrituração contábil e fiscal, apuração de tributos, folha de pagamento e entrega das obrigações acessórias da CONTRATANTE."
        : "Fornecimento de produtos ou serviços ao escritório, conforme proposta aceita pelas partes.";

    public static string Titulo(ModeloContrato m) => m == ModeloContrato.Cliente ? "CONTRATO DE PRESTAÇÃO DE SERVIÇOS CONTÁBEIS" : "CONTRATO DE FORNECIMENTO";

    private static string Qualificacao(string nome, string? doc, string? endereco, string? municipio, string? uf)
    {
        var d = doc switch
        {
            { Length: 14 } x => $", inscrita no CNPJ sob o nº {Vorticis.Domain.Cadastros.Cnpj.Formatar(x)}",
            { Length: 11 } x => $", inscrito(a) no CPF sob o nº {Vorticis.Domain.Cadastros.Cpf.Formatar(x)}",
            _ => "",
        };
        var e = string.Join(", ", new[] { endereco, municipio is null ? null : municipio + (uf is null ? "" : "/" + uf) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return $"{nome}{d}{(e.Length > 0 ? $", com endereço em {e}" : "")}";
    }

    private static string Periodo(Periodicidade p) => p switch { Periodicidade.Anual => "por ano", Periodicidade.Unico => "em parcela única", _ => "por mês" };

    public static string Gerar(DadosEscritorio escritorio, PessoaEscritorio pessoa, ContratoEscritorio c)
    {
        var esc = Qualificacao(escritorio.RazaoSocial, escritorio.Cnpj, escritorio.Endereco, escritorio.Municipio, escritorio.Uf);
        var outra = Qualificacao(pessoa.Nome, pessoa.Documento, pessoa.Endereco, pessoa.Municipio, pessoa.Uf);
        var (contratante, contratada) = c.Modelo == ModeloContrato.Cliente ? (outra, esc) : (esc, outra);
        var valor = c.Valor.ToString("N2", Vorticis.Domain.Comum.Formato.PtBr);
        var venc = c.DiaVencimento is { } dia && c.Periodicidade != Periodicidade.Unico ? $", com vencimento no dia {dia}" : "";
        var vigencia = (c.Fim is { } f ? $"de {c.Inicio:dd/MM/yyyy} a {f:dd/MM/yyyy}" : $"a partir de {c.Inicio:dd/MM/yyyy}, pelo prazo de {c.PrazoMeses} meses")
                       + (c.RenovacaoAutomatica ? $", renovando-se automaticamente por iguais períodos de {c.PrazoMeses} meses, salvo manifestação em contrário de qualquer das partes" : "");
        var reajuste = c.IndiceReajuste == "NENHUM" ? "O valor não terá reajuste automático; eventual alteração será acordada por escrito entre as partes."
            : c.IndiceReajuste == "SALARIO" ? "O valor será reajustado anualmente na mesma proporção do salário mínimo nacional."
            : $"O valor será reajustado anualmente pela variação do {c.IndiceReajuste} acumulada nos últimos 12 meses.";
        var clausulas = new List<string>
        {
            $"CONTRATANTE: {contratante}.",
            $"CONTRATADA: {contratada}.",
            $"CLÁUSULA 1ª – DO OBJETO. {c.Objeto.Trim()}",
            $"CLÁUSULA 2ª – DO PREÇO. Pelo objeto deste contrato, a CONTRATANTE pagará à CONTRATADA R$ {valor} {Periodo(c.Periodicidade)}{venc}.",
            $"CLÁUSULA 3ª – DO REAJUSTE. {reajuste}",
            $"CLÁUSULA 4ª – DA VIGÊNCIA. Este contrato vigora {vigencia}.",
            c.Modelo == ModeloContrato.Cliente
                ? "CLÁUSULA 5ª – DAS OBRIGAÇÕES. A CONTRATANTE entregará à CONTRATADA, nos prazos combinados, os documentos e informações necessários aos serviços; a CONTRATADA executará os serviços com zelo e sigilo, observadas as normas do Conselho Federal de Contabilidade."
                : "CLÁUSULA 5ª – DAS OBRIGAÇÕES. A CONTRATADA entregará os produtos ou serviços nas condições e prazos combinados; a CONTRATANTE efetuará os pagamentos nas datas acordadas.",
            "CLÁUSULA 6ª – DA RESCISÃO. Qualquer das partes poderá rescindir este contrato mediante aviso por escrito com 30 (trinta) dias de antecedência, sem prejuízo dos valores devidos até a data da rescisão.",
            $"CLÁUSULA 7ª – DO FORO. As partes elegem o foro da comarca de {(string.IsNullOrWhiteSpace(c.Foro) ? escritorio.Municipio ?? "sede da CONTRATADA" : c.Foro.Trim())} para dirimir as questões deste contrato.",
            $"E, por estarem de acordo, assinam este instrumento em duas vias de igual teor.",
        };
        return string.Join("\n\n", clausulas);
    }

    /// <summary>Contrato em PDF: título, cláusulas e assinaturas das partes.</summary>
    public static Vorticis.Application.Relatorios.DocumentoRelatorio Documento(DadosEscritorio escritorio, PessoaEscritorio pessoa, ContratoEscritorio c)
    {
        var (contratante, contratada) = c.Modelo == ModeloContrato.Cliente ? (pessoa.Nome, escritorio.RazaoSocial) : (escritorio.RazaoSocial, pessoa.Nome);
        var blocos = c.Texto.Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Select(t => new Vorticis.Application.Relatorios.Bloco(Texto: t.Trim())).ToList();
        return new Vorticis.Application.Relatorios.DocumentoRelatorio($"{Titulo(c.Modelo)} Nº {c.Numero}", [], blocos,
            Assinaturas: [$"{contratante}\nCONTRATANTE", $"{contratada}\nCONTRATADA"]);
    }
}

/// <summary>Regras puras do escritório: recorrência das tarefas e vencimento dos honorários.</summary>
public static class RegrasEscritorio
{
    /// <summary>Título, descrição e vencimento da tarefa de cada obrigação ainda não cumprida ("DCTFWeb – 03/2027").</summary>
    public static IEnumerable<(string Titulo, string? Descricao, DateOnly Vencimento)> TarefasDeObrigacoes(IEnumerable<Vorticis.Application.Obrigacoes.ItemObrigacao> itens)
        => itens.Where(i => i.Status != Vorticis.Application.Obrigacoes.StatusObrigacao.Cumprida)
                .Select(i => ($"{i.Ocorrencia.Definicao.Nome} – {i.Ocorrencia.CompetenciaTexto}",
                              (string?)$"{i.Ocorrencia.Definicao.Orgao}. Gerada pelo calendário de obrigações; marque como cumprida lá também.", i.Ocorrencia.Vencimento))
                .Select(t => (t.Item1.Length > 150 ? t.Item1[..150] : t.Item1, t.Item2, t.Vencimento));

    public static DateOnly Mes(DateOnly d) => new(d.Year, d.Month, 1);

    /// <summary>Dia do mês limitado ao último dia (31 em fevereiro vira 28/29).</summary>
    public static DateOnly NoDia(DateOnly mes, int dia) => new(mes.Year, mes.Month, Math.Min(Math.Max(dia, 1), DateTime.DaysInMonth(mes.Year, mes.Month)));

    /// <summary>Próximo vencimento de uma tarefa recorrente (mantém o dia; no mês curto, o último dia).</summary>
    public static DateOnly? Proxima(DateOnly vencimento, Recorrencia r) => r switch
    {
        Recorrencia.Mensal => NoDia(Mes(vencimento).AddMonths(1), vencimento.Day),
        Recorrencia.Anual => NoDia(Mes(vencimento).AddYears(1), vencimento.Day),
        _ => null,
    };

    public static bool Vigente(ContratoHonorario c, DateOnly competencia)
        => Mes(c.Inicio) <= competencia && (c.Fim is null || Mes(c.Fim.Value) >= competencia);

    /// <summary>O contrato gera cobrança na competência: mensal todo mês; anual só no mês do início; especial nunca (lançada no Financeiro).</summary>
    public static bool CobraNaCompetencia(ContratoHonorario c, DateOnly competencia) => Vigente(c, competencia) && c.Periodicidade switch
    {
        PeriodicidadeHonorario.Mensal => true,
        PeriodicidadeHonorario.Anual => competencia.Month == c.Inicio.Month,
        _ => false,
    };

    /// <summary>
    /// Parcelas de um honorário lançado no Financeiro: a primeira na competência informada e as seguintes a cada intervalo da frequência;
    /// o vencimento fica no dia escolhido de cada mês (31 vira o último dia nos meses curtos): no mês seguinte ao da competência (regime de
    /// competência: o serviço do mês é cobrado no mês seguinte) ou no próprio mês (regime de caixa). Com pagamento à vista sai uma cobrança só,
    /// já recebida, com o vencimento na data do pagamento.
    /// </summary>
    public static IReadOnlyList<CobrancaHonorario> Parcelas(long pessoa, DateOnly competencia, decimal valor, int dia, FrequenciaParcelas frequencia, int quantidade,
                                                            TipoCobranca tipo = TipoCobranca.Honorario, string? descricao = null,
                                                            bool vencimentoNoMesSeguinte = false, DateOnly? pagoAVistaEm = null)
    {
        if (pagoAVistaEm is { } pago)
            return [new CobrancaHonorario(0, pessoa, Mes(competencia), valor, pago, SituacaoCobranca.Recebida, pago, valor, null, tipo, descricao, null, null, "Pagamento à vista")];
        var n = frequencia == FrequenciaParcelas.Unica ? 1 : Math.Max(1, quantidade);
        var passo = Math.Max(1, (int)frequencia);
        return Enumerable.Range(0, n).Select(i =>
        {
            var comp = Mes(competencia).AddMonths(i * passo);
            return new CobrancaHonorario(0, pessoa, comp, valor, NoDia(vencimentoNoMesSeguinte ? comp.AddMonths(1) : comp, dia), SituacaoCobranca.Aberta, null, null, null, tipo, descricao,
                                         n > 1 ? i + 1 : null, n > 1 ? n : null);
        }).ToList();
    }

    public static string Sql(this PeriodicidadeHonorario p) => p switch { PeriodicidadeHonorario.Anual => "ANUAL", PeriodicidadeHonorario.Especial => "ESPECIAL", _ => "MENSAL" };
    public static PeriodicidadeHonorario PeriodicidadeHonorarioDe(string s) => s switch { "ANUAL" => PeriodicidadeHonorario.Anual, "ESPECIAL" => PeriodicidadeHonorario.Especial, _ => PeriodicidadeHonorario.Mensal };
    public static string Rotulo(this PeriodicidadeHonorario p) => p switch { PeriodicidadeHonorario.Anual => "Anual", PeriodicidadeHonorario.Especial => "Especial", _ => "Mensal" };
    public static string Sql(this TipoCobranca t) => t == TipoCobranca.Avulsa ? "AVULSA" : "HONORARIO";
    public static TipoCobranca TipoCobrancaDe(string s) => s == "AVULSA" ? TipoCobranca.Avulsa : TipoCobranca.Honorario;
    public static string Rotulo(this TipoCobranca t) => t == TipoCobranca.Avulsa ? "Avulsa" : "Honorário";
    public static string Rotulo(this FrequenciaParcelas f) => f switch
    {
        FrequenciaParcelas.Mensal => "Mensal", FrequenciaParcelas.Bimestral => "Bimestral", FrequenciaParcelas.Trimestral => "Trimestral",
        FrequenciaParcelas.Semestral => "Semestral", FrequenciaParcelas.Anual => "Anual", _ => "Parcela única",
    };

    /// <summary>
    /// Cobranças da competência para os contratos vigentes cujo cliente ainda não tem cobrança nela; o vencimento fica no dia do contrato no
    /// mês seguinte (regime de competência) ou no próprio mês (regime de caixa).
    /// </summary>
    public static IReadOnlyList<CobrancaHonorario> GerarCobrancas(IEnumerable<ContratoHonorario> contratos, DateOnly competencia, IReadOnlySet<long> jaCobradas,
                                                                  bool vencimentoNoMesSeguinte = false)
    {
        competencia = Mes(competencia);
        var mesVenc = vencimentoNoMesSeguinte ? competencia.AddMonths(1) : competencia;
        return contratos.Where(c => CobraNaCompetencia(c, competencia) && !jaCobradas.Contains(c.PessoaId))
                        .Select(c => new CobrancaHonorario(0, c.PessoaId, competencia, c.Valor, NoDia(mesVenc, c.DiaVencimento), SituacaoCobranca.Aberta, null, null, c.PessoaNome, Descricao: "Honorários"))
                        .ToList();
    }

    public static string Sql(this SituacaoTarefa s) => s switch
    {
        SituacaoTarefa.Andamento => "ANDAMENTO", SituacaoTarefa.Concluida => "CONCLUIDA", SituacaoTarefa.Cancelada => "CANCELADA", _ => "PENDENTE",
    };
    public static SituacaoTarefa SituacaoTarefaDe(string s) => s switch
    {
        "ANDAMENTO" => SituacaoTarefa.Andamento, "CONCLUIDA" => SituacaoTarefa.Concluida, "CANCELADA" => SituacaoTarefa.Cancelada, _ => SituacaoTarefa.Pendente,
    };
    public static string Rotulo(this SituacaoTarefa s) => s switch
    {
        SituacaoTarefa.Andamento => "Em andamento", SituacaoTarefa.Concluida => "Concluída", SituacaoTarefa.Cancelada => "Cancelada", _ => "Pendente",
    };
    public static string Sql(this Recorrencia r) => r switch { Recorrencia.Mensal => "MENSAL", Recorrencia.Anual => "ANUAL", _ => "NENHUMA" };
    public static Recorrencia RecorrenciaDe(string s) => s switch { "MENSAL" => Recorrencia.Mensal, "ANUAL" => Recorrencia.Anual, _ => Recorrencia.Nenhuma };
    public static string Rotulo(this Recorrencia r) => r switch { Recorrencia.Mensal => "Todo mês", Recorrencia.Anual => "Todo ano", _ => "Não repete" };
    public static string Sql(this SituacaoCobranca s) => s switch { SituacaoCobranca.Recebida => "RECEBIDA", SituacaoCobranca.Cancelada => "CANCELADA", _ => "ABERTA" };
    public static SituacaoCobranca SituacaoCobrancaDe(string s) => s switch { "RECEBIDA" => SituacaoCobranca.Recebida, "CANCELADA" => SituacaoCobranca.Cancelada, _ => SituacaoCobranca.Aberta };
    public static string Sql(this Periodicidade p) => p switch { Periodicidade.Anual => "ANUAL", Periodicidade.Unico => "UNICO", _ => "MENSAL" };
    public static Periodicidade PeriodicidadeDe(string s) => s switch { "ANUAL" => Periodicidade.Anual, "UNICO" => Periodicidade.Unico, _ => Periodicidade.Mensal };
    /// <summary>
    /// Parcelas do contrato para o Financeiro › Honorários: a partir do mês do início, durante o prazo (meses): mensal, uma por mês; anual,
    /// uma a cada 12 meses; parcela única, uma só. O dia do vencimento é o do contrato, no mês seguinte (competência) ou no mesmo mês (caixa).
    /// </summary>
    public static IReadOnlyList<CobrancaHonorario> ParcelasDoContrato(ContratoEscritorio c, int prazoMeses, bool vencimentoNoMesSeguinte, DateOnly? aPartirDe = null)
    {
        var prazo = Math.Max(1, prazoMeses);
        var (freq, n) = c.Periodicidade switch
        {
            Periodicidade.Anual => (FrequenciaParcelas.Anual, (prazo + 11) / 12),
            Periodicidade.Unico => (FrequenciaParcelas.Unica, 1),
            _ => (FrequenciaParcelas.Mensal, prazo),
        };
        return Parcelas(c.PessoaId, aPartirDe ?? c.Inicio, c.Valor, c.DiaVencimento ?? 10, freq, n, TipoCobranca.Honorario,
                        "Honorários", vencimentoNoMesSeguinte)
               .Select(p => p with { ContratoId = c.Id > 0 ? c.Id : null }).ToList();
    }

    /// <summary>
    /// Rateia uma baixa (única ou múltipla) entre os títulos selecionados, proporcionalmente ao valor de cada título e ajustando
    /// eventual diferença de centavos no último título para fechar exatamente o total recebido, os juros e a multa.
    /// </summary>
    public static IReadOnlyList<(CobrancaHonorario Cobranca, decimal ValorRecebido, decimal Juros, decimal Multa)> RatearBaixa(
        IReadOnlyList<CobrancaHonorario> cobrancas, decimal valorTotal, decimal jurosTotal = 0m, decimal multaTotal = 0m)
    {
        if (cobrancas.Count == 0) return [];
        if (cobrancas.Count == 1) return [(cobrancas[0], valorTotal, jurosTotal, multaTotal)];
        var principalTotal = cobrancas.Sum(c => c.Valor);
        var padrao = valorTotal == principalTotal + jurosTotal + multaTotal;
        var resultado = new List<(CobrancaHonorario, decimal, decimal, decimal)>(cobrancas.Count);
        decimal jAcum = 0m, mAcum = 0m, vAcum = 0m;
        for (var i = 0; i < cobrancas.Count; i++)
        {
            var c = cobrancas[i];
            var ultimo = i == cobrancas.Count - 1;
            var j = ultimo ? jurosTotal - jAcum : principalTotal > 0 ? Math.Round(jurosTotal * c.Valor / principalTotal, 2, MidpointRounding.AwayFromZero) : 0m;
            var m = ultimo ? multaTotal - mAcum : principalTotal > 0 ? Math.Round(multaTotal * c.Valor / principalTotal, 2, MidpointRounding.AwayFromZero) : 0m;
            var v = ultimo ? valorTotal - vAcum
                  : padrao ? c.Valor + j + m
                  : principalTotal > 0 ? Math.Round(valorTotal * c.Valor / principalTotal, 2, MidpointRounding.AwayFromZero) : 0m;
            jAcum += j; mAcum += m; vAcum += v;
            resultado.Add((c, v, j, m));
        }
        return resultado;
    }

    /// <summary>
    /// Gera as novas parcelas de uma renegociação a partir de cobranças em aberto de um mesmo cliente,
    /// aplicando juros, multa e desconto opcionais e dividindo o total em <paramref name="quantidadeParcelas"/> parcelas
    /// (diferença de centavos na primeira parcela).
    /// </summary>
    public static IReadOnlyList<CobrancaHonorario> RenegociarParcelas(
        IReadOnlyList<CobrancaHonorario> originais,
        decimal juros,
        decimal multa,
        decimal desconto,
        int quantidadeParcelas,
        DateOnly primeiroVencimento,
        int intervaloDias = 0,
        string? descricao = null)
    {
        if (originais.Count == 0 || quantidadeParcelas < 1) return [];
        var total = Math.Round(originais.Sum(c => c.Valor) + Math.Max(0m, juros) + Math.Max(0m, multa) - Math.Max(0m, desconto), 2, MidpointRounding.AwayFromZero);
        if (total <= 0) return [];
        var pessoaId = originais[0].PessoaId;
        var pessoaNome = originais[0].PessoaNome;
        var desc = string.IsNullOrWhiteSpace(descricao) ? "Renegociação de honorários" : descricao.Trim();
        var parte = Math.Floor(total / quantidadeParcelas * 100m) / 100m;
        var resto = Math.Round(total - parte * quantidadeParcelas, 2, MidpointRounding.AwayFromZero);
        var lista = new List<CobrancaHonorario>(quantidadeParcelas);
        for (var i = 0; i < quantidadeParcelas; i++)
        {
            var venc = intervaloDias > 0
                ? primeiroVencimento.AddDays(i * intervaloDias)
                : new DateOnly(primeiroVencimento.AddMonths(i).Year, primeiroVencimento.AddMonths(i).Month,
                               Math.Min(primeiroVencimento.Day, DateTime.DaysInMonth(primeiroVencimento.AddMonths(i).Year, primeiroVencimento.AddMonths(i).Month)));
            var valor = i == 0 ? Math.Round(parte + resto, 2, MidpointRounding.AwayFromZero) : parte;
            lista.Add(new CobrancaHonorario(0, pessoaId, Mes(venc), valor, venc, SituacaoCobranca.Aberta, null, null,
                pessoaNome, TipoCobranca.Avulsa, desc, i + 1, quantidadeParcelas));
        }
        return lista;
    }

    /// <summary>Meses entre uma parcela e a seguinte, pela periodicidade do contrato.</summary>
    public static int PassoMeses(Periodicidade p) => p == Periodicidade.Anual ? 12 : 1;

    /// <summary>
    /// Próximo bloco de parcelas do contrato (Estender parcelas e renovação automática): começa na competência seguinte à da última parcela
    /// e mantém o vencimento da última (mês seguinte ou mesmo mês da competência).
    /// </summary>
    public static IReadOnlyList<CobrancaHonorario> ProximasParcelas(ContratoEscritorio c, CobrancaHonorario ultima)
    {
        var noMesSeguinte = Mes(ultima.Vencimento) > Mes(ultima.Competencia);
        return ParcelasDoContrato(c, c.PrazoMeses, noMesSeguinte, Mes(ultima.Competencia).AddMonths(PassoMeses(c.Periodicidade)));
    }

    /// <summary>Prazo em meses entre o início e o fim do contrato (fim no último dia do prazo); null se indeterminado.</summary>
    public static int? PrazoMeses(DateOnly inicio, DateOnly? fim)
    {
        if (fim is not { } f) return null;
        var depois = f.AddDays(1);
        var meses = (depois.Year - inicio.Year) * 12 + depois.Month - inicio.Month + (depois.Day > inicio.Day ? 1 : 0);
        return Math.Max(1, meses);
    }

    /// <summary>Fim do contrato pelo prazo: o dia anterior ao mesmo dia do início, <paramref name="meses"/> meses depois (0: indeterminado).</summary>
    public static DateOnly? FimPeloPrazo(DateOnly inicio, int meses) => meses <= 0 ? null : inicio.AddMonths(meses).AddDays(-1);

    public static string Rotulo(this Periodicidade p) => p switch { Periodicidade.Anual => "Anual", Periodicidade.Unico => "Parcela única", _ => "Mensal" };

    /// <summary>Confere o cadastro do cliente/fornecedor do escritório (devolve os erros).</summary>
    public static IReadOnlyList<string> Validar(PessoaEscritorio p)
    {
        var erros = new List<string>();
        if (p.Codigo <= 0) erros.Add("Informe o código (número maior que zero).");
        if (string.IsNullOrWhiteSpace(p.Nome)) erros.Add("Informe o nome ou a razão social.");
        if (!p.Cliente && !p.Fornecedor) erros.Add("Marque se é cliente, fornecedor ou os dois.");
        if (p.Documento is { Length: > 0 } d && !(d.Length == 14 && Vorticis.Domain.Cadastros.Cnpj.Valido(d) || d.Length == 11 && Vorticis.Domain.Cadastros.Cpf.Valido(d)))
            erros.Add("CPF ou CNPJ inválido.");
        if (p.Uf is { Length: > 0 } uf && uf.Length != 2) erros.Add("UF com 2 letras.");
        return erros;
    }

    /// <summary>Regimes do cadastro do cliente (mesmos rótulos do cadastro de empresas).</summary>
    public static IReadOnlyList<(Vorticis.Application.Cadastros.RegimeTributario Regime, string Rotulo)> Regimes { get; } =
    [
        (Vorticis.Application.Cadastros.RegimeTributario.SimplesNacional, "Simples Nacional"), (Vorticis.Application.Cadastros.RegimeTributario.LucroPresumido, "Lucro Presumido"),
        (Vorticis.Application.Cadastros.RegimeTributario.LucroReal, "Lucro Real"), (Vorticis.Application.Cadastros.RegimeTributario.MEI, "MEI"),
        (Vorticis.Application.Cadastros.RegimeTributario.LucroArbitrado, "Lucro Arbitrado"), (Vorticis.Application.Cadastros.RegimeTributario.ImuneIsenta, "Imune/isenta"),
    ];

    public static Vorticis.Application.Cadastros.RegimeTributario? RegimeDe(string? texto)
    {
        var t = (texto ?? "").Trim();
        return Regimes.Where(r => string.Equals(r.Rotulo, t, StringComparison.CurrentCultureIgnoreCase)).Select(r => (Vorticis.Application.Cadastros.RegimeTributario?)r.Regime)
                      .FirstOrDefault();
    }

    /// <summary>O que falta no cliente para cadastrá-lo como empresa nos módulos marcados (mesmas exigências do cadastro de empresas).</summary>
    public static IReadOnlyList<string> ValidarParaModulos(PessoaEscritorio p)
    {
        var erros = new List<string>();
        if (p.Modulos == Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum) return erros;
        const string prefixo = "Para cadastrar o cliente nos módulos marcados, ";
        if (p.Documento is not { Length: 14 }) erros.Add(prefixo + "informe o CNPJ (empresa).");
        if (p.Cnae is not { Length: 7 }) erros.Add(prefixo + "informe o CNAE principal (7 dígitos).");
        if (p.NaturezaJuridica is not { Length: 4 }) erros.Add(prefixo + "informe a natureza jurídica (4 dígitos).");
        if (p.CodMunicipioIbge is not { Length: 7 }) erros.Add(prefixo + "informe o município IBGE (7 dígitos).");
        if (p.Uf is not { Length: 2 }) erros.Add(prefixo + "informe a UF.");
        if (RegimeDe(p.Regime) is null) erros.Add(prefixo + "escolha o regime tributário.");
        if (p.InicioAtividades is null) erros.Add(prefixo + "informe o início das atividades.");
        return erros;
    }

    public static IReadOnlyList<string> Validar(ContratoEscritorio c)
    {
        var erros = new List<string>();
        if (c.PessoaId <= 0) erros.Add(c.Modelo == ModeloContrato.Cliente ? "Escolha o cliente." : "Escolha o fornecedor.");
        if (string.IsNullOrWhiteSpace(c.Objeto)) erros.Add("Informe o objeto do contrato.");
        if (c.Valor < 0) erros.Add("O valor não pode ser negativo.");
        if (c.DiaVencimento is < 1 or > 31) erros.Add("Dia de vencimento: de 1 a 31.");
        if (c.Fim is { } f && f < c.Inicio) erros.Add("O fim do contrato não pode ser anterior ao início.");
        if (string.IsNullOrWhiteSpace(c.Texto)) erros.Add("Gere o texto do contrato antes de gravar.");
        return erros;
    }

    public static string Rotulo(this SituacaoCobranca s) => s switch { SituacaoCobranca.Recebida => "Recebida", SituacaoCobranca.Cancelada => "Cancelada", _ => "Em aberto" };
}
