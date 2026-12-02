using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Vorticis.Application.Cadastros;
using Vorticis.Application.Seguranca;
using Vorticis.Domain.Comum;
using Vorticis.Domain.Seguranca;
using Vorticis.Fiscal.Documentos;
using Vorticis.Fiscal.Duplicatas;
using Vorticis.Fiscal.Produtos;
using Vorticis.Fiscal.Sped;
using Vorticis.Infra;

namespace Vorticis.Fiscal.Integracao;

/// <summary>
/// Pacote de integração entre o Vorticis Gerencial (na empresa cliente) e a Vorticis Suite (no escritório contábil):
/// arquivo .zip contendo participantes, produtos, notas fiscais (entrada/saída), duplicatas/baixas financeiras e, opcionalmente,
/// a posição de estoque para o inventário (bloco H). A importação é idempotente: reimportar o mesmo arquivo não duplica registros.
/// </summary>
public sealed record PacoteGerencial(
    int Versao,
    DateTimeOffset GeradoEm,
    string EmpresaCnpj,
    string EmpresaRazaoSocial,
    DateOnly Inicio,
    DateOnly Fim,
    IReadOnlyList<ParticipantePacote> Participantes,
    IReadOnlyList<ProdutoPacote> Produtos,
    IReadOnlyList<DocumentoPacote> Documentos,
    DateOnly? DataEstoque = null,
    IReadOnlyList<ItemEstoquePacote>? Estoque = null);

public sealed record ParticipantePacote(
    string Codigo, string Nome, string? NomeFantasia, string? CpfCnpj, string? InscricaoEstadual, string? Uf,
    string? CodMunicipioIbge, string? Municipio, string? Email, string? Telefone, bool Cliente, bool Fornecedor,
    string? Cep, string? Logradouro, string? Numero, string? Complemento, string? Bairro);

public sealed record ProdutoPacote(
    int Codigo, string Descricao, string Unidade, string? Ncm, string? Cest, string? Gtin, string Origem, string TipoItem,
    string? CfopEntrada, string? CfopSaida, string? CstIcmsEntrada, string? CstIcmsSaida,
    decimal AliqIcms, decimal AliqIpi, decimal AliqPis, decimal AliqCofins);

public sealed record DocumentoPacote(
    TipoOperacao Operacao, ModeloDocumento Modelo, string Serie, string Numero, string? Chave, DateOnly Emissao, DateOnly DataLivro,
    string? Natureza, string? ParticipanteCpfCnpj, string ParticipanteCodigo, string ParticipanteNome, string? Observacoes,
    IReadOnlyList<ItemDocumentoPacote> Itens, IReadOnlyList<ParcelaPacote> Parcelas);

public sealed record ItemDocumentoPacote(
    int? ProdutoCodigo, string? CodProduto, string? Descricao, string? Ncm, string? Cest, string Cfop, string? Unidade,
    decimal Quantidade, decimal ValorUnitario, decimal Desconto, decimal Frete, decimal Seguro, decimal Outras,
    string? CstIcms, string? Origem, decimal BcIcms, decimal AliqIcms, decimal Icms, decimal BcIcmsSt, decimal IcmsSt,
    string? CstIpi, decimal BcIpi, decimal AliqIpi, decimal Ipi,
    string? CstPis, decimal BcPis, decimal AliqPis, decimal Pis,
    string? CstCofins, decimal BcCofins, decimal AliqCofins, decimal Cofins,
    decimal BcIss, decimal AliqIss, decimal Iss, string? Gtin,
    TributosReforma? Reforma = null, bool CreditaIbsCbs = true);

public sealed record ParcelaPacote(string Numero, DateOnly Vencimento, decimal Valor, IReadOnlyList<BaixaPacote> Baixas);

public sealed record BaixaPacote(DateOnly Data, decimal Principal, decimal Juros, decimal Multa, decimal Desconto, string? ContaDisponivel);

public sealed record ItemEstoquePacote(int ProdutoCodigo, string Descricao, string Unidade, decimal Quantidade, decimal CustoUnitario);

public sealed record PacoteGerencialExportado(byte[] ConteudoZip, string NomeArquivo, PacoteGerencial Pacote);

public sealed record ResumoImportacaoGerencial(
    int ParticipantesCriados, int ProdutosCriados, int NotasImportadas, int NotasJaExistentes,
    int BaixasRegistradas, bool InventarioImportado, IReadOnlyList<string> Avisos);

/// <summary>Exporta e importa o pacote de integração entre o Vorticis Gerencial e o Vorticis Fiscal / Suíte.</summary>
public sealed class ServicoIntegracaoGerencial(VorticisApp app, ServicosFiscais fiscal)
{
    public const int VersaoAtual = 1;
    private const string NomeEntradaJson = "pacote.json";

    private static readonly JsonSerializerOptions OpcoesJson = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    private async Task<(string RazaoSocial, string Cnpj)?> ObterEmpresaAsync(long empresaId, CancellationToken ct)
    {
        await using var con = await app.DataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT razao_social, cnpj FROM core.empresa WHERE id = @e", con);
        cmd.Parameters.AddWithValue("e", empresaId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? (r.GetString(0), r.GetString(1)) : null;
    }

    /// <summary>Gera o pacote .zip do período com participantes, produtos, notas fiscais, duplicatas/baixas e estoque opcional.</summary>
    public async Task<Resultado<PacoteGerencialExportado>> ExportarAsync(
        long empresaId, DateOnly inicio, DateOnly fim, long usuarioId,
        DateOnly? dataEstoque = null, IReadOnlyList<ItemEstoquePacote>? estoque = null, CancellationToken ct = default)
    {
        var p = await app.Autorizador.ObterAsync(usuarioId, empresaId, ct);
        if (!p.Administrador && !p.Pode(Permissao.FiscalDocumentosConsultar) && !p.Pode(Permissao.ErpRelatorios)
            && !p.Pode(Permissao.ErpVendas) && !p.Pode(Permissao.ErpCompras))
            return Resultado<PacoteGerencialExportado>.Falha("Seu perfil não permite exportar dados para a contabilidade.");
        if (fim < inicio) return Resultado<PacoteGerencialExportado>.Falha("A data final não pode ser anterior à data inicial.");

        var emp = await ObterEmpresaAsync(empresaId, ct);
        if (emp is null) return Resultado<PacoteGerencialExportado>.Falha("Empresa não encontrada.");

        var docsRes = await fiscal.Documentos.ConsultarAsync(empresaId, new FiltroDocumentos(inicio, fim, Situacao: SituacaoDocumento.Autorizada), usuarioId, ct);
        if (!docsRes.Sucesso) return Resultado<PacoteGerencialExportado>.Falha(docsRes.Erros);

        var participantes = await app.Participantes.ListarAsync(empresaId, usuarioId, ct);
        var partPorId = participantes.ToDictionary(x => x.Id);

        var prodsRes = await fiscal.Produtos.ListarAsync(empresaId, false, null, usuarioId, ct);
        var produtos = prodsRes.Sucesso ? prodsRes.Valor : [];
        var prodPorId = produtos.ToDictionary(x => x.Id);

        var usadosPart = new HashSet<long>();
        var usadosProd = new HashSet<long>();
        var docsPacote = new List<DocumentoPacote>();

        foreach (var resumo in docsRes.Valor)
        {
            var ob = await fiscal.Digitacao.ObterAsync(empresaId, resumo.Id, usuarioId, ct);
            if (!ob.Sucesso) continue;
            var d = ob.Valor;
            usadosPart.Add(d.ParticipanteId);
            partPorId.TryGetValue(d.ParticipanteId, out var part);

            var itens = new List<ItemDocumentoPacote>(d.Itens.Count);
            foreach (var i in d.Itens)
            {
                int? codProd = null;
                if (i.ProdutoId is { } pid && prodPorId.TryGetValue(pid, out var pr))
                {
                    usadosProd.Add(pid);
                    codProd = pr.Codigo;
                }
                itens.Add(new ItemDocumentoPacote(
                    codProd, i.CodProduto, i.Descricao, i.Ncm, i.Cest, i.Cfop, i.Unidade,
                    i.Quantidade, i.ValorUnitario, i.Desconto, i.Frete, i.Seguro, i.Outras,
                    i.CstIcms, i.Origem, i.BcIcms, i.AliqIcms, i.Icms, i.BcIcmsSt, i.IcmsSt,
                    i.CstIpi, i.BcIpi, i.AliqIpi, i.Ipi,
                    i.CstPis, i.BcPis, i.AliqPis, i.Pis,
                    i.CstCofins, i.BcCofins, i.AliqCofins, i.Cofins,
                    i.BcIss, i.AliqIss, i.Iss, i.Gtin, i.Reforma, i.CreditaIbsCbs));
            }

            var dupsRes = await fiscal.Duplicatas.ConsultarAsync(empresaId, new FiltroDuplicatas(DocumentoId: d.Id), usuarioId, ct);
            var parcelas = new List<ParcelaPacote>();
            if (dupsRes.Sucesso)
            {
                var vivas = dupsRes.Valor.Where(x => x.Situacao != SituacaoDuplicata.Cancelada).ToList();
                var baixasRes = vivas.Count > 0
                    ? await fiscal.Duplicatas.BaixasAsync(empresaId, vivas.Select(x => x.Id).ToList(), usuarioId, ct)
                    : Resultado<IReadOnlyList<BaixaDuplicata>>.Ok([]);
                var baixasPorDup = baixasRes.Sucesso
                    ? baixasRes.Valor.GroupBy(b => b.DuplicataId).ToDictionary(g => g.Key, g => g.ToList())
                    : new Dictionary<long, List<BaixaDuplicata>>();

                foreach (var dup in vivas)
                {
                    var bx = baixasPorDup.TryGetValue(dup.Id, out var lb)
                        ? lb.Select(b => new BaixaPacote(b.Data, b.Principal, b.Juros, b.Multa, b.Desconto, b.ContaDisponivel)).ToList()
                        : [];
                    parcelas.Add(new ParcelaPacote(dup.Parcela, dup.Vencimento, dup.Valor, bx));
                }
            }

            docsPacote.Add(new DocumentoPacote(
                d.Operacao, d.Modelo, d.Serie, d.Numero, d.Chave, d.Emissao, d.DataLivro, d.Natureza,
                part?.CpfCnpj, part?.Codigo ?? "", part?.Nome ?? resumo.NomeParticipante ?? "", d.Observacoes, itens, parcelas));
        }

        if (estoque is { Count: > 0 })
            foreach (var e in estoque)
                if (produtos.FirstOrDefault(x => x.Codigo == e.ProdutoCodigo) is { } pr) usadosProd.Add(pr.Id);

        var partsExport = participantes
            .Where(x => usadosPart.Contains(x.Id))
            .Select(x => new ParticipantePacote(x.Codigo, x.Nome, x.NomeFantasia, x.CpfCnpj, x.InscricaoEstadual, x.Uf,
                x.CodMunicipioIbge, x.Municipio, x.Email, x.Telefone, x.Cliente, x.Fornecedor,
                x.Cep, x.Logradouro, x.Numero, x.Complemento, x.Bairro))
            .ToList();

        var prodsExport = produtos
            .Where(x => usadosProd.Contains(x.Id))
            .Select(x => new ProdutoPacote(x.Codigo, x.Descricao, x.Unidade, x.Ncm, x.Cest, x.Gtin, x.Origem, x.TipoItem,
                x.CfopEntrada, x.CfopSaida, x.CstIcmsEntrada, x.CstIcmsSaida, x.AliqIcms, x.AliqIpi, x.AliqPis, x.AliqCofins))
            .ToList();

        var pacote = new PacoteGerencial(
            VersaoAtual, DateTimeOffset.Now, emp.Value.Cnpj, emp.Value.RazaoSocial, inicio, fim,
            partsExport, prodsExport, docsPacote, dataEstoque, estoque);

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry(NomeEntradaJson, CompressionLevel.Optimal);
            await using var s = entry.Open();
            await JsonSerializer.SerializeAsync(s, pacote, OpcoesJson, ct);
        }

        var cnpjLimpo = new string(emp.Value.Cnpj.Where(char.IsAsciiDigit).ToArray());
        var nomeArquivo = $"vorticis_gerencial_{cnpjLimpo}_{inicio:yyyyMMdd}_{fim:yyyyMMdd}.zip";
        return Resultado<PacoteGerencialExportado>.Ok(new PacoteGerencialExportado(ms.ToArray(), nomeArquivo, pacote));
    }

    /// <summary>Lê e valida o pacote .zip gerado pelo Vorticis Gerencial (para prévia antes de importar).</summary>
    public static Resultado<PacoteGerencial> LerPacote(byte[] conteudoZip)
    {
        try
        {
            using var ms = new MemoryStream(conteudoZip);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
            var entry = zip.GetEntry(NomeEntradaJson);
            if (entry is null) return Resultado<PacoteGerencial>.Falha("Arquivo inválido: não é um pacote gerado pelo Vorticis Gerencial.");
            using var s = entry.Open();
            var pacote = JsonSerializer.Deserialize<PacoteGerencial>(s, OpcoesJson);
            if (pacote is null) return Resultado<PacoteGerencial>.Falha("Não foi possível ler os dados do pacote.");
            if (pacote.Versao > VersaoAtual) return Resultado<PacoteGerencial>.Falha($"Este pacote foi gerado por uma versão mais nova do Vorticis Gerencial (formato v{pacote.Versao}). Atualize a Vorticis Suite.");
            return Resultado<PacoteGerencial>.Ok(pacote);
        }
        catch (Exception ex)
        {
            return Resultado<PacoteGerencial>.Falha($"Arquivo corrompido ou formato desconhecido: {ex.Message}");
        }
    }

    /// <summary>
    /// Importa o pacote para a empresa ativa de forma idempotente (sem duplicar participantes, produtos, notas nem baixas).
    /// </summary>
    public async Task<Resultado<ResumoImportacaoGerencial>> ImportarAsync(
        long empresaId, PacoteGerencial pacote, long usuarioId,
        bool importarBaixas = true, bool importarEstoque = true, string? contaPadraoBaixa = null,
        string? contaEstoque = null, CancellationToken ct = default)
    {
        if (await app.Autorizador.VerificarAsync(usuarioId, empresaId, Permissao.FiscalDocumentosImportar, ct) is { } negado)
            return Resultado<ResumoImportacaoGerencial>.Falha(negado);

        var emp = await ObterEmpresaAsync(empresaId, ct);
        if (emp is null) return Resultado<ResumoImportacaoGerencial>.Falha("Empresa não encontrada.");

        var cnpjAtiva = Digitos(emp.Value.Cnpj);
        var cnpjPacote = Digitos(pacote.EmpresaCnpj);
        if (cnpjAtiva != cnpjPacote)
            return Resultado<ResumoImportacaoGerencial>.Falha(
                $"O pacote pertence à empresa {pacote.EmpresaRazaoSocial} (CNPJ {pacote.EmpresaCnpj}), diferente da empresa ativa {emp.Value.RazaoSocial} (CNPJ {emp.Value.Cnpj}). Selecione a empresa correta no topo.");

        var avisos = new List<string>();
        int partsCriados = 0, prodsCriados = 0, notasImportadas = 0, notasIgnoradas = 0, baixasRegistradas = 0;
        var inventarioImportado = false;

        // 1. Participantes
        var partsExistentes = (await app.Participantes.ListarAsync(empresaId, usuarioId, ct)).ToList();
        long? AcharParticipante(string? cpfCnpj, string? codigo, string? nome)
        {
            var doc = Digitos(cpfCnpj);
            if (doc.Length > 0 && partsExistentes.FirstOrDefault(x => Digitos(x.CpfCnpj) == doc) is { } porDoc) return porDoc.Id;
            if (!string.IsNullOrWhiteSpace(codigo) && partsExistentes.FirstOrDefault(x => x.Codigo == codigo.Trim()) is { } porCod) return porCod.Id;
            if (!string.IsNullOrWhiteSpace(nome) && partsExistentes.FirstOrDefault(x => string.Equals(x.Nome, nome.Trim(), StringComparison.OrdinalIgnoreCase)) is { } porNome) return porNome.Id;
            return null;
        }

        foreach (var p in pacote.Participantes)
        {
            if (AcharParticipante(p.CpfCnpj, p.Codigo, p.Nome) is not null) continue;
            var novo = new Participante(0, "", p.Nome, p.NomeFantasia, p.CpfCnpj, p.InscricaoEstadual, p.Uf,
                p.CodMunicipioIbge, p.Municipio, p.Email, p.Telefone, p.Cliente, p.Fornecedor, null, true,
                Cep: p.Cep, Logradouro: p.Logradouro, Numero: p.Numero, Complemento: p.Complemento, Bairro: p.Bairro);
            var r = await app.Participantes.GravarAsync(empresaId, novo, usuarioId, ct);
            if (!r.Sucesso) { avisos.Add($"Participante \"{p.Nome}\": {string.Join("; ", r.Erros)}"); continue; }
            partsCriados++;
            partsExistentes = (await app.Participantes.ListarAsync(empresaId, usuarioId, ct)).ToList();
        }

        // 2. Produtos
        var prodsRes = await fiscal.Produtos.ListarAsync(empresaId, false, null, usuarioId, ct);
        var prodsExistentes = prodsRes.Sucesso ? prodsRes.Valor.ToList() : [];
        var prodPorCodPacote = new Dictionary<int, Produto>();
        foreach (var pr in pacote.Produtos)
        {
            var achado = prodsExistentes.FirstOrDefault(x => x.Codigo == pr.Codigo)
                         ?? (!string.IsNullOrWhiteSpace(pr.Gtin) ? prodsExistentes.FirstOrDefault(x => x.Gtin == pr.Gtin) : null);
            if (achado is not null) { prodPorCodPacote[pr.Codigo] = achado; continue; }
            var novo = new Produto(0, pr.Codigo, pr.Descricao, pr.Unidade, pr.Ncm, pr.Cest, pr.Gtin, pr.Origem, pr.TipoItem,
                pr.CfopEntrada, pr.CfopSaida, pr.CstIcmsEntrada, pr.CstIcmsSaida, pr.AliqIcms, pr.AliqIpi, pr.AliqPis, pr.AliqCofins);
            var r = await fiscal.Produtos.GravarAsync(empresaId, novo, usuarioId, ct);
            if (!r.Sucesso) { avisos.Add($"Produto {pr.Codigo} – {pr.Descricao}: {string.Join("; ", r.Erros)}"); continue; }
            prodsCriados++;
            var recarregados = await fiscal.Produtos.ListarAsync(empresaId, false, null, usuarioId, ct);
            if (recarregados.Sucesso)
            {
                prodsExistentes = recarregados.Valor.ToList();
                if (prodsExistentes.FirstOrDefault(x => x.Id == r.Valor) is { } gravado) prodPorCodPacote[pr.Codigo] = gravado;
            }
        }

        // 3. Notas fiscais + duplicatas/baixas
        var existentesPeriodo = await fiscal.Documentos.ConsultarAsync(empresaId, new FiltroDocumentos(pacote.Inicio.AddDays(-5), pacote.Fim.AddDays(5)), usuarioId, ct);
        var docsExistentes = existentesPeriodo.Sucesso ? existentesPeriodo.Valor.ToList() : [];
        var podeBaixar = importarBaixas && await app.Autorizador.VerificarAsync(usuarioId, empresaId, Permissao.FiscalDuplicatasBaixar, ct) is null;

        foreach (var d in pacote.Documentos)
        {
            var partId = AcharParticipante(d.ParticipanteCpfCnpj, d.ParticipanteCodigo, d.ParticipanteNome);
            if (partId is null)
            {
                avisos.Add($"Nota {d.Numero}/{d.Serie}: participante \"{d.ParticipanteNome}\" não cadastrado.");
                continue;
            }

            var existente = (!string.IsNullOrWhiteSpace(d.Chave)
                ? docsExistentes.FirstOrDefault(x => x.Chave == d.Chave)
                : null)
                ?? docsExistentes.FirstOrDefault(x => x.Operacao == d.Operacao && x.Modelo == d.Modelo && x.Serie == d.Serie
                    && x.Numero == d.Numero && x.ParticipanteId == partId.Value);

            long docId;
            if (existente is not null)
            {
                notasIgnoradas++;
                docId = existente.Id;
            }
            else
            {
                var itens = d.Itens.Select(i =>
                {
                    long? prodId = i.ProdutoCodigo is { } pc && prodPorCodPacote.TryGetValue(pc, out var pr) ? pr.Id : null;
                    return new ItemFiscal(0, i.CodProduto, i.Descricao, i.Ncm, i.Cest, i.Cfop, i.Unidade,
                        i.Quantidade, i.ValorUnitario, 0, i.Desconto, i.Frete, i.Seguro, i.Outras, 0,
                        i.CstIcms, i.Origem, i.BcIcms, i.AliqIcms, i.Icms, i.BcIcmsSt, i.IcmsSt,
                        i.CstIpi, i.BcIpi, i.AliqIpi, i.Ipi,
                        i.CstPis, i.BcPis, i.AliqPis, i.Pis,
                        i.CstCofins, i.BcCofins, i.AliqCofins, i.Cofins,
                        i.BcIss, i.AliqIss, i.Iss, i.Gtin, prodId,
                        Reforma: i.Reforma, CreditaIbsCbs: i.CreditaIbsCbs);
                }).ToList();

                var totais = CalculadoraNota.Totalizar(itens, new TotaisDocumento(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, 0, 0, 0));
                var parcelas = d.Parcelas.Count > 0
                    ? d.Parcelas.Select(x => new ParcelaDuplicata(x.Numero, x.Vencimento, x.Valor)).ToList()
                    : null;

                var doc = new DocumentoDigitado(0, d.Operacao, d.Modelo, d.Serie, d.Numero, d.Chave, d.Emissao, d.DataLivro,
                    d.Natureza, partId.Value, null, totais, itens, Observacoes: d.Observacoes, Parcelas: parcelas);

                var gr = await fiscal.Digitacao.GravarAsync(empresaId, doc, usuarioId, ct);
                if (!gr.Sucesso) { avisos.Add($"Nota {d.Numero}/{d.Serie}: {string.Join("; ", gr.Erros)}"); continue; }
                notasImportadas++;
                docId = gr.Valor;
            }

            // 4. Baixas financeiras das parcelas da nota
            if (podeBaixar && d.Parcelas.Any(x => x.Baixas.Count > 0))
            {
                var dupsRes = await fiscal.Duplicatas.ConsultarAsync(empresaId, new FiltroDuplicatas(DocumentoId: docId), usuarioId, ct);
                if (dupsRes.Sucesso)
                {
                    var dups = dupsRes.Valor;
                    var baixasAtuaisRes = dups.Count > 0
                        ? await fiscal.Duplicatas.BaixasAsync(empresaId, dups.Select(x => x.Id).ToList(), usuarioId, ct)
                        : Resultado<IReadOnlyList<BaixaDuplicata>>.Ok([]);
                    var baixasAtuais = baixasAtuaisRes.Sucesso ? baixasAtuaisRes.Valor : [];

                    foreach (var parc in d.Parcelas.Where(x => x.Baixas.Count > 0))
                    {
                        var dup = dups.FirstOrDefault(x => x.Parcela == parc.Numero) ?? dups.FirstOrDefault(x => x.Vencimento == parc.Vencimento && x.Valor == parc.Valor);
                        if (dup is null || !dup.EmAberto) continue;
                        var existentesDup = baixasAtuais.Where(b => b.DuplicataId == dup.Id).ToList();

                        foreach (var bx in parc.Baixas)
                        {
                            if (existentesDup.Any(e => e.Data == bx.Data && e.Principal == bx.Principal && e.Juros == bx.Juros && e.Multa == bx.Multa && e.Desconto == bx.Desconto))
                                continue;
                            var conta = !string.IsNullOrWhiteSpace(bx.ContaDisponivel) ? bx.ContaDisponivel : contaPadraoBaixa;
                            if (string.IsNullOrWhiteSpace(conta))
                            {
                                avisos.Add($"Baixa da nota {d.Numero}/{d.Serie} (parcela {parc.Numero}): sem conta bancária/caixa informada.");
                                continue;
                            }
                            var rb = await fiscal.Duplicatas.BaixarAsync(empresaId, new NovaBaixa(dup.Id, bx.Data, bx.Principal, bx.Juros, bx.Multa, bx.Desconto, conta), usuarioId, ct);
                            if (rb.Sucesso) baixasRegistradas++;
                            else avisos.Add($"Baixa da nota {d.Numero}/{d.Serie} (parcela {parc.Numero}): {string.Join("; ", rb.Erros)}");
                        }
                    }
                }
            }
        }

        // 5. Estoque → Inventário (Bloco H), se incluído no pacote e solicitado
        if (importarEstoque && pacote.Estoque is { Count: > 0 } itensEstoque && pacote.DataEstoque is { } dataEst)
        {
            var invsRes = await fiscal.OutrosLancamentosEfd.InventariosAsync(empresaId, usuarioId, ct);
            var jaExiste = invsRes.Sucesso && invsRes.Valor.Any(i => i.Data == dataEst);
            if (!jaExiste)
            {
                var itensInv = new List<ItemInventario>();
                foreach (var e in itensEstoque.Where(x => x.Quantidade > 0))
                {
                    if (prodPorCodPacote.TryGetValue(e.ProdutoCodigo, out var pr)
                        || prodsExistentes.FirstOrDefault(x => x.Codigo == e.ProdutoCodigo) is { } pr2 && (pr = pr2) is not null)
                        itensInv.Add(new ItemInventario(pr.Id, pr.Codigo, pr.Descricao, e.Unidade, e.Quantidade, e.CustoUnitario, Math.Round(e.Quantidade * e.CustoUnitario, 2)));
                }
                if (itensInv.Count > 0)
                {
                    var contaInv = !string.IsNullOrWhiteSpace(contaEstoque)
                        ? contaEstoque.Trim()
                        : await ResolverContaEstoqueAsync(empresaId, usuarioId, ct);
                    var inv = new Inventario(0, dataEst, "01", OutrosLancamentosEfd.CompetenciaSugerida(dataEst), contaInv, itensInv);
                    var ri = await fiscal.OutrosLancamentosEfd.GravarInventarioAsync(empresaId, inv, usuarioId, ct);
                    if (ri.Sucesso) inventarioImportado = true;
                    else avisos.Add($"Inventário de {dataEst:dd/MM/yyyy}: {string.Join("; ", ri.Erros)}");
                }
            }
        }

        return Resultado<ResumoImportacaoGerencial>.Ok(new ResumoImportacaoGerencial(
            partsCriados, prodsCriados, notasImportadas, notasIgnoradas, baixasRegistradas, inventarioImportado, avisos));
    }

    private async Task<string> ResolverContaEstoqueAsync(long empresaId, long usuarioId, CancellationToken ct)
    {
        var contas = await app.PlanoContas.ListarAsync(empresaId, usuarioId, ct);
        var achada = contas
            .Where(c => c.Ativa && c.Analitica)
            .OrderBy(c => c.Codigo, StringComparer.Ordinal)
            .FirstOrDefault(c =>
                c.Descricao.Contains("estoque", StringComparison.OrdinalIgnoreCase)
                || c.Descricao.Contains("mercadoria", StringComparison.OrdinalIgnoreCase)
                || c.Codigo.StartsWith("1.1.04", StringComparison.Ordinal));
        return achada?.Codigo ?? "1.1.04.01";
    }

    private static string Digitos(string? texto) => string.IsNullOrWhiteSpace(texto) ? "" : new string(texto.Where(char.IsAsciiDigit).ToArray());
}
