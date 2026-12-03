namespace Vorticis.Fiscal.Documentos;

/// <summary>Modelo do documento fiscal eletrônico (coluna fiscal.documento.modelo).</summary>
public enum ModeloDocumento { NFe55, NFCe65, NFSe, CTe57 }

public enum TipoOperacao { Entrada, Saida }

public enum SituacaoDocumento { Autorizada, Cancelada, Denegada }

public static class ModelosExtensions
{
    public static string Codigo(this ModeloDocumento m) => m switch { ModeloDocumento.NFe55 => "55", ModeloDocumento.NFCe65 => "65", ModeloDocumento.CTe57 => "57", _ => "NFSE" };

    public static ModeloDocumento ModeloDe(string codigo) => codigo switch { "55" => ModeloDocumento.NFe55, "65" => ModeloDocumento.NFCe65, "57" => ModeloDocumento.CTe57, _ => ModeloDocumento.NFSe };

    public static string Rotulo(this ModeloDocumento m) => m switch { ModeloDocumento.NFe55 => "NF-e", ModeloDocumento.NFCe65 => "NFC-e", ModeloDocumento.CTe57 => "CT-e", _ => "NFS-e" };

    public static string Codigo(this TipoOperacao t) => t == TipoOperacao.Entrada ? "E" : "S";

    public static TipoOperacao OperacaoDe(string codigo) => codigo == "E" ? TipoOperacao.Entrada : TipoOperacao.Saida;

    public static string Rotulo(this TipoOperacao t) => t == TipoOperacao.Entrada ? "Entrada" : "Saída";

    public static string Codigo(this SituacaoDocumento s) => s switch { SituacaoDocumento.Cancelada => "CANCELADA", SituacaoDocumento.Denegada => "DENEGADA", _ => "AUTORIZADA" };

    public static SituacaoDocumento SituacaoDe(string codigo) => codigo switch
    {
        "CANCELADA" => SituacaoDocumento.Cancelada, "DENEGADA" => SituacaoDocumento.Denegada, _ => SituacaoDocumento.Autorizada,
    };

    public static string Rotulo(this SituacaoDocumento s) => s switch { SituacaoDocumento.Cancelada => "Cancelada", SituacaoDocumento.Denegada => "Denegada", _ => "Autorizada" };
}

/// <summary>Emitente, destinatário (NF-e) ou prestador/tomador (NFS-e).</summary>
public sealed record ParteDocumento(string? Documento, string? Nome, string? Uf, string? CodMunicipioIbge = null, string? Municipio = null,
                                    string? InscricaoEstadual = null, int? Crt = null)
{
    /// <summary>Emitente optante do Simples Nacional (CRT 1 ou 2 da NF-e); null quando a nota não informa o regime.</summary>
    public bool? OptanteSimples => Crt switch { 1 or 2 => true, 3 => false, _ => null };
}

/// <summary>Item da nota com CFOP, NCM, CST e tributos. NFS-e tem um único item, com o CFOP convencional <see cref="Cfop.Servico"/>.</summary>
public sealed record ItemFiscal(
    int Numero, string? CodProduto, string? Descricao, string? Ncm, string? Cest, string Cfop, string? Unidade,
    decimal Quantidade, decimal ValorUnitario, decimal ValorProduto, decimal Desconto, decimal Frete, decimal Seguro, decimal Outras,
    decimal ValorContabil,
    string? CstIcms, string? Origem, decimal BcIcms, decimal AliqIcms, decimal Icms, decimal BcIcmsSt, decimal IcmsSt,
    string? CstIpi, decimal BcIpi, decimal AliqIpi, decimal Ipi,
    string? CstPis, decimal BcPis, decimal AliqPis, decimal Pis,
    string? CstCofins, decimal BcCofins, decimal AliqCofins, decimal Cofins,
    decimal BcIss, decimal AliqIss, decimal Iss,
    string? Gtin = null, long? ProdutoId = null, long? CentroCustoId = null, string? CentroCustoCodigo = null, string? CfopOriginal = null,
    bool CreditaIcms = true, bool CreditaIpi = true, bool CreditaPis = true, bool CreditaCofins = true, bool SemRegra = false,
    TributosReforma? Reforma = null, bool CreditaIbsCbs = true);

/// <summary>
/// Grupos da reforma tributária no item: IBSCBS (CST, classificação tributária, base, IBS da UF, IBS do município e CBS, com o percentual de
/// redução de alíquota aplicado) e IS (Imposto Seletivo: CST, classificação, alíquota e valor).
/// </summary>
public sealed record TributosReforma(string? Cst, string? ClassTrib, decimal Base, decimal AliqIbsUf, decimal IbsUf, decimal AliqIbsMun, decimal IbsMun,
                                     decimal AliqCbs, decimal Cbs, decimal Reducao = 0, string? CstIs = null, string? ClassTribIs = null,
                                     decimal AliqIs = 0, decimal ImpostoSeletivo = 0)
{
    public decimal Ibs => IbsUf + IbsMun;
    public decimal IbsCbs => Ibs + Cbs;
}

/// <summary>Totais e retenções do documento.</summary>
public sealed record TotaisDocumento(
    decimal Produtos, decimal Desconto, decimal Frete, decimal Seguro, decimal Outras, decimal Total,
    decimal BcIcms, decimal Icms, decimal BcIcmsSt, decimal IcmsSt, decimal Ipi, decimal Pis, decimal Cofins, decimal Iss, bool IssRetido,
    decimal RetPis, decimal RetCofins, decimal RetCsll, decimal Irrf, decimal RetPrev,
    decimal Ibs = 0, decimal Cbs = 0, decimal ImpostoSeletivo = 0);

/// <summary>
/// Dados próprios do CT-e (modelo 57, procCTe): partes da prestação, percurso, tipo e o valor a receber. No documento, o emitente é a transportadora e
/// o "destinatário" é o tomador do serviço; o CFOP, o ICMS e o valor da prestação vão no único item.
/// </summary>
public sealed record DadosTransporte(
    ParteDocumento Tomador, ParteDocumento? Remetente, ParteDocumento? Destinatario, string? Modal, int TipoCte, string? MunicipioInicio, string? UfInicio,
    string? MunicipioFim, string? UfFim, string? CodMunicipioInicio, string? CodMunicipioFim, decimal ValorReceber, IReadOnlyList<string> ChavesNfe);

/// <summary>Documento como lido do XML, ainda sem a identificação de entrada/saída (que depende da empresa).</summary>
public sealed record DocumentoLido(
    ModeloDocumento Modelo, string Chave, string Numero, string Serie, DateOnly Emissao, DateOnly? EntradaSaida, string? NaturezaOperacao,
    SituacaoDocumento Situacao, int? TipoNf, ParteDocumento Emitente, ParteDocumento? Destinatario, TotaisDocumento Totais,
    IReadOnlyList<ItemFiscal> Itens, byte[] Xml, IReadOnlyList<Vorticis.Fiscal.Duplicatas.ParcelaDuplicata>? Duplicatas = null, DadosTransporte? Transporte = null)
{
    /// <summary>Competência fiscal do livro: data de entrada/saída, ou a emissão se não informada.</summary>
    public DateOnly DataLivro => EntradaSaida ?? Emissao;

    /// <summary>Soma do valor contábil dos itens menos o total da nota (diferença indica valor não lido ou arredondamento).</summary>
    public decimal DiferencaItens => Itens.Sum(i => i.ValorContabil) - Totais.Total;
}

/// <summary>O que um arquivo XML contém.</summary>
public abstract record LeituraXml;

public sealed record LeituraDocumento(DocumentoLido Documento) : LeituraXml;

/// <summary>Evento de cancelamento (NF-e e CT-e 110111; NFS-e e101101) da chave informada.</summary>
public sealed record LeituraCancelamento(string Chave) : LeituraXml;

public sealed record LeituraInvalida(string Motivo) : LeituraXml;
