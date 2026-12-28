using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Npgsql;
using Vorticis.Application.Seguranca;
using Vorticis.Domain.Cadastros;
using Vorticis.Domain.Comum;
using Vorticis.Domain.Seguranca;
using Vorticis.Fiscal.Postgres;

namespace Vorticis.Fiscal.Reinf;

/// <summary>Sócio cadastrado na empresa (core.socio) apto a receber lucros e dividendos.</summary>
public sealed record SocioLucro(long Id, string Nome, char TipoPessoa, string? CpfCnpj, decimal? Participacao)
{
    public string TipoTexto => TipoPessoa == 'J' ? "PJ" : "PF";
    public string Rotulo => $"{Nome} ({TipoTexto}{(Participacao is > 0 ? $" · {Participacao:0.##}%" : "")})";
}

/// <summary>Lançamento de distribuição de lucros/dividendos para um sócio (EFD-Reinf natureza 12001).</summary>
public sealed record DistribuicaoLucro(long Id, long SocioId, string SocioNome, char TipoPessoa, string? CpfCnpj,
                                       DateOnly Competencia, DateOnly DataPagamento, decimal Valor,
                                       string NaturezaRendimento = "12001", string? Observacao = null);

/// <summary>Evento XML gerado para a série R-4000 da EFD-Reinf (R-4010, R-4020, R-4099).</summary>
public sealed record EventoReinf(long Id, DateOnly Competencia, string Tipo, string Referencia, string EventoId,
                                 string Xml, string Status, string? Recibo, DateTimeOffset GeradoEm);

/// <summary>Resumo anual de lucros e dividendos distribuídos por sócio (Informe para IRPF/conferência).</summary>
public sealed record InformeLucroSocio(long SocioId, string Nome, char TipoPessoa, string? CpfCnpj, int Pagamentos, decimal TotalAnual);

public sealed record ResumoGeracaoReinf(int Gerados, IReadOnlyList<string> Avisos);

/// <summary>Regras puras de rateio societário e consolidação do informe anual de lucros.</summary>
public static class RegrasReinfLucros
{
    public const string NaturezaLucrosDividendos = "12001";

    /// <summary>
    /// Rateia <paramref name="valorTotal"/> proporcionalmente ao % de participação dos sócios (ou em partes iguais
    /// quando nenhum sócio tem % cadastrado), ajustando eventuais centavos no sócio de maior participação.
    /// </summary>
    public static IReadOnlyList<(SocioLucro Socio, decimal Valor)> RatearPorParticipacao(decimal valorTotal, IReadOnlyList<SocioLucro> socios)
    {
        if (valorTotal <= 0 || socios.Count == 0) return [];
        var total = Math.Round(valorTotal, 2, MidpointRounding.AwayFromZero);
        var comPct = socios.Where(s => s.Participacao is > 0).ToList();
        var lista = new List<(SocioLucro Socio, decimal Valor)>();

        if (comPct.Count > 0)
        {
            var somaPct = comPct.Sum(s => s.Participacao!.Value);
            foreach (var s in comPct)
                lista.Add((s, Math.Floor(total * (s.Participacao!.Value / somaPct) * 100m) / 100m));
        }
        else
        {
            var parte = Math.Floor(total / socios.Count * 100m) / 100m;
            foreach (var s in socios) lista.Add((s, parte));
        }

        var soma = lista.Sum(x => x.Valor);
        var diff = Math.Round(total - soma, 2, MidpointRounding.AwayFromZero);
        if (diff != 0 && lista.Count > 0)
        {
            var idxMaior = 0;
            for (var i = 1; i < lista.Count; i++)
                if (lista[i].Valor > lista[idxMaior].Valor) idxMaior = i;
            lista[idxMaior] = (lista[idxMaior].Socio, Math.Round(lista[idxMaior].Valor + diff, 2, MidpointRounding.AwayFromZero));
        }
        return lista.Where(x => x.Valor > 0).ToList();
    }

    public static IReadOnlyList<InformeLucroSocio> ConsolidarInforme(IReadOnlyList<DistribuicaoLucro> distribuicoes) =>
        distribuicoes.GroupBy(d => (d.SocioId, d.SocioNome, d.TipoPessoa, d.CpfCnpj))
            .OrderBy(g => g.Key.SocioNome)
            .Select(g => new InformeLucroSocio(g.Key.SocioId, g.Key.SocioNome, g.Key.TipoPessoa, g.Key.CpfCnpj, g.Count(), g.Sum(x => x.Valor)))
            .ToList();
}

/// <summary>Geradores de XML da EFD-Reinf v2.1.2 (série R-4000: R-4010, R-4020 e R-4099).</summary>
public static class GeradoresReinf
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");

    public static string GerarId(string cnpj, DateTime agora, int seq)
    {
        var raiz = Cnpj.SomenteDigitos(cnpj).PadRight(8, '0')[..8] + "000000";
        return $"ID1{raiz}{agora:yyyyMMddHHmmss}{seq:00000}";
    }

    private static string Valor(decimal v) => v.ToString("0.00", Pt);
    private static string Periodo(DateOnly d) => d.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    private static string Data(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>R-4010 – Pagamentos/créditos a beneficiário Pessoa Física (natureza 12001 – Lucros e dividendos).</summary>
    public static string R4010(string id, string cnpj, DateOnly perApur, SocioLucro socio, IReadOnlyList<DistribuicaoLucro> pagamentos, int ambiente = 2)
    {
        XNamespace ns = "http://www.reinf.esocial.gov.br/schemas/evt4010PagtoBeneficiarioPF/v2_01_02";
        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null),
            new XElement(ns + "Reinf",
                new XElement(ns + "evtRetPF", new XAttribute("id", id),
                    new XElement(ns + "ideEvento",
                        new XElement(ns + "indRetif", 1),
                        new XElement(ns + "perApur", Periodo(perApur)),
                        new XElement(ns + "tpAmb", ambiente),
                        new XElement(ns + "procEmi", 1),
                        new XElement(ns + "verProc", "Vorticis")),
                    new XElement(ns + "ideContri",
                        new XElement(ns + "tpInsc", 1),
                        new XElement(ns + "nrInsc", Cnpj.SomenteDigitos(cnpj)[..Math.Min(8, Cnpj.SomenteDigitos(cnpj).Length)])),
                    new XElement(ns + "ideEstab",
                        new XElement(ns + "tpInscEstab", 1),
                        new XElement(ns + "nrInscEstab", Cnpj.SomenteDigitos(cnpj)),
                        new XElement(ns + "ideBenef",
                            new XElement(ns + "cpfBenef", Cnpj.SomenteDigitos(socio.CpfCnpj ?? "")),
                            new XElement(ns + "nmBenef", socio.Nome),
                            new XElement(ns + "idePgto",
                                new XElement(ns + "natRend", RegrasReinfLucros.NaturezaLucrosDividendos),
                                pagamentos.OrderBy(p => p.DataPagamento).Select(p =>
                                    new XElement(ns + "infoPgto",
                                        new XElement(ns + "dtFG", Data(p.DataPagamento)),
                                        new XElement(ns + "vlrRendBruto", Valor(p.Valor)),
                                        new XElement(ns + "vlrRendTrib", "0,00"),
                                        new XElement(ns + "vlrIR", "0,00")))))))));
        return doc.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>R-4020 – Pagamentos/créditos a beneficiário Pessoa Jurídica (natureza 12001 – Lucros e dividendos).</summary>
    public static string R4020(string id, string cnpj, DateOnly perApur, SocioLucro socio, IReadOnlyList<DistribuicaoLucro> pagamentos, int ambiente = 2)
    {
        XNamespace ns = "http://www.reinf.esocial.gov.br/schemas/evt4020PagtoBeneficiarioPJ/v2_01_02";
        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null),
            new XElement(ns + "Reinf",
                new XElement(ns + "evtRetPJ", new XAttribute("id", id),
                    new XElement(ns + "ideEvento",
                        new XElement(ns + "indRetif", 1),
                        new XElement(ns + "perApur", Periodo(perApur)),
                        new XElement(ns + "tpAmb", ambiente),
                        new XElement(ns + "procEmi", 1),
                        new XElement(ns + "verProc", "Vorticis")),
                    new XElement(ns + "ideContri",
                        new XElement(ns + "tpInsc", 1),
                        new XElement(ns + "nrInsc", Cnpj.SomenteDigitos(cnpj)[..Math.Min(8, Cnpj.SomenteDigitos(cnpj).Length)])),
                    new XElement(ns + "ideEstab",
                        new XElement(ns + "tpInscEstab", 1),
                        new XElement(ns + "nrInscEstab", Cnpj.SomenteDigitos(cnpj)),
                        new XElement(ns + "ideBenef",
                            new XElement(ns + "cnpjBenef", Cnpj.SomenteDigitos(socio.CpfCnpj ?? "")),
                            new XElement(ns + "nmBenef", socio.Nome),
                            new XElement(ns + "idePgto",
                                new XElement(ns + "natRend", RegrasReinfLucros.NaturezaLucrosDividendos),
                                pagamentos.OrderBy(p => p.DataPagamento).Select(p =>
                                    new XElement(ns + "infoPgto",
                                        new XElement(ns + "dtFG", Data(p.DataPagamento)),
                                        new XElement(ns + "vlrBruto", Valor(p.Valor))))))))));
        return doc.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>R-4099 – Fechamento (fechRet = 0) ou Reabertura (fechRet = 1) dos eventos da série R-4000.</summary>
    public static string R4099(string id, string cnpj, DateOnly perApur, bool fechar = true, int ambiente = 2)
    {
        XNamespace ns = "http://www.reinf.esocial.gov.br/schemas/evt4099FechamentoDirf/v2_01_02";
        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null),
            new XElement(ns + "Reinf",
                new XElement(ns + "evtFech", new XAttribute("id", id),
                    new XElement(ns + "ideEvento",
                        new XElement(ns + "perApur", Periodo(perApur)),
                        new XElement(ns + "tpAmb", ambiente),
                        new XElement(ns + "procEmi", 1),
                        new XElement(ns + "verProc", "Vorticis")),
                    new XElement(ns + "ideContri",
                        new XElement(ns + "tpInsc", 1),
                        new XElement(ns + "nrInsc", Cnpj.SomenteDigitos(cnpj)[..Math.Min(8, Cnpj.SomenteDigitos(cnpj).Length)])),
                    new XElement(ns + "infoFech",
                        new XElement(ns + "fechRet", fechar ? 0 : 1)))));
        return doc.ToString(SaveOptions.DisableFormatting);
    }
}

/// <summary>
/// Obrigações › EFD-Reinf (Lucros R-4000): lançamento de lucros e dividendos distribuídos aos sócios (individual ou por rateio
/// societário), geração e exportação dos XMLs R-4010, R-4020 e R-4099 e informe anual por sócio.
/// </summary>
public sealed class ServicoReinfLucros(NpgsqlDataSource ds, Autorizador autorizador)
{
    private static DateOnly Mes(DateOnly d) => new(d.Year, d.Month, 1);

    private async Task<bool> PodeVerAsync(long usuario, long empresa, CancellationToken ct)
    {
        var p = await autorizador.ObterAsync(usuario, empresa, ct);
        return p.Pode(Permissao.FiscalApurar) || p.Pode(Permissao.FiscalRelatorios);
    }

    public async Task<Resultado<IReadOnlyList<SocioLucro>>> ListarSociosAsync(long empresa, long usuario, CancellationToken ct = default)
    {
        if (!await PodeVerAsync(usuario, empresa, ct)) return Resultado<IReadOnlyList<SocioLucro>>.Falha("Acesso negado.");
        await using var cmd = ds.CreateCommand("""
            SELECT id, nome, tipo_pessoa, cpf_cnpj, participacao
              FROM core.socio
             WHERE empresa_id = @e AND (data_saida IS NULL OR data_saida >= CURRENT_DATE)
             ORDER BY nome
            """).Com("e", empresa);
        var res = new List<SocioLucro>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            res.Add(new SocioLucro(r.GetInt64(0), r.GetString(1), r.GetString(2)[0], r.IsDBNull(3) ? null : r.GetString(3), r.IsDBNull(4) ? null : r.GetDecimal(4)));
        return Resultado<IReadOnlyList<SocioLucro>>.Ok(res);
    }

    public async Task<Resultado<IReadOnlyList<DistribuicaoLucro>>> ListarAsync(long empresa, int ano, long usuario, CancellationToken ct = default)
    {
        if (!await PodeVerAsync(usuario, empresa, ct)) return Resultado<IReadOnlyList<DistribuicaoLucro>>.Falha("Acesso negado.");
        await using var cmd = ds.CreateCommand("""
            SELECT d.id, d.socio_id, s.nome, s.tipo_pessoa, s.cpf_cnpj, d.competencia, d.data_pagamento, d.valor, d.natureza_rendimento, d.observacao
              FROM fiscal.distribuicao_lucro d
              JOIN core.socio s ON s.id = d.socio_id
             WHERE d.empresa_id = @e AND EXTRACT(YEAR FROM d.data_pagamento) = @a
             ORDER BY d.data_pagamento DESC, s.nome
            """).Com("e", empresa).Com("a", ano);
        var res = new List<DistribuicaoLucro>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            res.Add(new DistribuicaoLucro(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3)[0],
                r.IsDBNull(4) ? null : r.GetString(4), r.GetFieldValue<DateOnly>(5), r.GetFieldValue<DateOnly>(6),
                r.GetDecimal(7), r.GetString(8), r.IsDBNull(9) ? null : r.GetString(9)));
        return Resultado<IReadOnlyList<DistribuicaoLucro>>.Ok(res);
    }

    public async Task<Resultado<long>> LancarAsync(long empresa, long socioId, DateOnly competencia, DateOnly dataPagamento, decimal valor,
                                                   string? observacao, long usuario, CancellationToken ct = default)
    {
        if (await autorizador.NegarAsync<long>(usuario, empresa, Permissao.FiscalApurar, ct) is { } negado) return negado;
        if (valor <= 0) return Resultado<long>.Falha("Informe um valor maior que zero.");
        await using var cmd = ds.CreateCommand("""
            INSERT INTO fiscal.distribuicao_lucro (empresa_id, socio_id, competencia, data_pagamento, valor, natureza_rendimento, observacao, criado_por)
            SELECT @e, s.id, @c, @dp, @v, '12001', NULLIF(@o, ''), @u
              FROM core.socio s WHERE s.id = @s AND s.empresa_id = @e
            RETURNING id
            """).Com("e", empresa).Com("s", socioId).Com("c", Mes(competencia)).Com("dp", dataPagamento)
                .Com("v", valor).Com("o", observacao?.Trim() ?? "").Com("u", usuario);
        var id = await cmd.ExecuteScalarAsync(ct);
        return id is null ? Resultado<long>.Falha("Sócio não encontrado nesta empresa.") : Resultado<long>.Ok(Convert.ToInt64(id));
    }

    public async Task<Resultado<int>> LancarRateioAsync(long empresa, DateOnly competencia, DateOnly dataPagamento, decimal valorTotal,
                                                        string? observacao, long usuario, CancellationToken ct = default)
    {
        if (await autorizador.NegarAsync<int>(usuario, empresa, Permissao.FiscalApurar, ct) is { } negado) return negado;
        if (valorTotal <= 0) return Resultado<int>.Falha("Informe o valor total de lucros a distribuir.");
        var socios = await ListarSociosAsync(empresa, usuario, ct);
        if (!socios.Sucesso) return Resultado<int>.Falha(socios.Erros);
        if (socios.Valor!.Count == 0) return Resultado<int>.Falha("Cadastre os sócios em Cadastros › Empresas (aba Sócios) antes de distribuir lucros.");

        var parcelas = RegrasReinfLucros.RatearPorParticipacao(valorTotal, socios.Valor);
        await using var con = await ds.OpenConnectionAsync(ct);
        await using var tx = await con.BeginTransactionAsync(ct);
        foreach (var (s, v) in parcelas)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO fiscal.distribuicao_lucro (empresa_id, socio_id, competencia, data_pagamento, valor, natureza_rendimento, observacao, criado_por)
                VALUES (@e, @s, @c, @dp, @v, '12001', NULLIF(@o, ''), @u)
                """, con, tx);
            cmd.Parameters.AddWithValue("e", empresa);
            cmd.Parameters.AddWithValue("s", s.Id);
            cmd.Parameters.AddWithValue("c", Mes(competencia));
            cmd.Parameters.AddWithValue("dp", dataPagamento);
            cmd.Parameters.AddWithValue("v", v);
            cmd.Parameters.AddWithValue("o", observacao?.Trim() ?? "");
            cmd.Parameters.AddWithValue("u", usuario);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Resultado<int>.Ok(parcelas.Count);
    }

    public async Task<Resultado> ExcluirAsync(long empresa, long id, long usuario, CancellationToken ct = default)
    {
        if (await autorizador.VerificarAsync(usuario, empresa, Permissao.FiscalApurar, ct) is { } negado) return Resultado.Falha(negado);
        await using var cmd = ds.CreateCommand("DELETE FROM fiscal.distribuicao_lucro WHERE id = @i AND empresa_id = @e").Com("i", id).Com("e", empresa);
        return await cmd.ExecuteNonQueryAsync(ct) == 1 ? Resultado.Ok() : Resultado.Falha("Registro não encontrado.");
    }

    public async Task<Resultado<IReadOnlyList<EventoReinf>>> ListarEventosAsync(long empresa, DateOnly competencia, long usuario, CancellationToken ct = default)
    {
        if (!await PodeVerAsync(usuario, empresa, ct)) return Resultado<IReadOnlyList<EventoReinf>>.Falha("Acesso negado.");
        await using var cmd = ds.CreateCommand("""
            SELECT id, competencia, tipo, referencia, evento_id, xml, status, recibo, gerado_em
              FROM fiscal.reinf_evento
             WHERE empresa_id = @e AND competencia = @c
             ORDER BY tipo, referencia
            """).Com("e", empresa).Com("c", Mes(competencia));
        var res = new List<EventoReinf>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            res.Add(new EventoReinf(r.GetInt64(0), r.GetFieldValue<DateOnly>(1), r.GetString(2), r.GetString(3), r.GetString(4),
                r.GetString(5), r.GetString(6), r.IsDBNull(7) ? null : r.GetString(7), r.GetFieldValue<DateTimeOffset>(8)));
        return Resultado<IReadOnlyList<EventoReinf>>.Ok(res);
    }

    public async Task<Resultado<ResumoGeracaoReinf>> GerarEventosAsync(long empresa, DateOnly competencia, int ambiente, long usuario, CancellationToken ct = default)
    {
        if (await autorizador.NegarAsync<ResumoGeracaoReinf>(usuario, empresa, Permissao.FiscalApurar, ct) is { } negado) return negado;
        var comp = Mes(competencia);
        var fim = comp.AddMonths(1).AddDays(-1);
        string? cnpj;
        await using (var cmdEmp = ds.CreateCommand("SELECT cnpj FROM core.empresa WHERE id = @e").Com("e", empresa))
            cnpj = await cmdEmp.ExecuteScalarAsync(ct) as string;
        if (string.IsNullOrWhiteSpace(cnpj)) return Resultado<ResumoGeracaoReinf>.Falha("Empresa não encontrada.");

        var todos = await ListarAsync(empresa, comp.Year, usuario, ct);
        if (!todos.Sucesso) return Resultado<ResumoGeracaoReinf>.Falha(todos.Erros);
        var doMes = todos.Valor!.Where(d => d.DataPagamento >= comp && d.DataPagamento <= fim).ToList();
        var socios = (await ListarSociosAsync(empresa, usuario, ct)).Valor!.ToDictionary(s => s.Id);
        var avisos = new List<string>();
        var agora = DateTime.Now;
        var seq = 0;
        var gerados = 0;

        await using var con = await ds.OpenConnectionAsync(ct);
        await using var tx = await con.BeginTransactionAsync(ct);

        async Task SalvarEventoAsync(string tipo, string referencia, string eventoId, string xml)
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO fiscal.reinf_evento (empresa_id, competencia, tipo, referencia, evento_id, xml, status, gerado_por)
                VALUES (@e, @c, @t, @r, @eid, @x, 'GERADO', @u)
                ON CONFLICT (empresa_id, competencia, tipo, referencia) DO UPDATE
                   SET evento_id = EXCLUDED.evento_id, xml = EXCLUDED.xml, status = 'GERADO', gerado_em = now(), gerado_por = EXCLUDED.gerado_por
                """, con, tx);
            cmd.Parameters.AddWithValue("e", empresa);
            cmd.Parameters.AddWithValue("c", comp);
            cmd.Parameters.AddWithValue("t", tipo);
            cmd.Parameters.AddWithValue("r", referencia);
            cmd.Parameters.AddWithValue("eid", eventoId);
            cmd.Parameters.AddWithValue("x", xml);
            cmd.Parameters.AddWithValue("u", usuario);
            await cmd.ExecuteNonQueryAsync(ct);
            gerados++;
        }

        if (doMes.Count == 0)
            avisos.Add($"Nenhuma distribuição de lucros paga em {comp:MM/yyyy}; gerado apenas o fechamento R-4099.");

        foreach (var g in doMes.GroupBy(d => d.SocioId))
        {
            if (!socios.TryGetValue(g.Key, out var socio)) continue;
            var doc = Cnpj.SomenteDigitos(socio.CpfCnpj ?? "");
            if (socio.TipoPessoa == 'J')
            {
                if (doc.Length != 14) { avisos.Add($"Sócio PJ {socio.Nome}: informe um CNPJ válido (14 dígitos) em Cadastros › Empresas."); continue; }
                var eid = GeradoresReinf.GerarId(cnpj, agora, ++seq);
                await SalvarEventoAsync("R-4020", doc, eid, GeradoresReinf.R4020(eid, cnpj, comp, socio, [.. g], ambiente));
            }
            else
            {
                if (doc.Length != 11) { avisos.Add($"Sócio PF {socio.Nome}: informe um CPF válido (11 dígitos) em Cadastros › Empresas."); continue; }
                var eid = GeradoresReinf.GerarId(cnpj, agora, ++seq);
                await SalvarEventoAsync("R-4010", doc, eid, GeradoresReinf.R4010(eid, cnpj, comp, socio, [.. g], ambiente));
            }
        }

        var idFech = GeradoresReinf.GerarId(cnpj, agora, ++seq);
        await SalvarEventoAsync("R-4099", Cnpj.SomenteDigitos(cnpj), idFech, GeradoresReinf.R4099(idFech, cnpj, comp, fechar: true, ambiente));

        await tx.CommitAsync(ct);
        return Resultado<ResumoGeracaoReinf>.Ok(new ResumoGeracaoReinf(gerados, avisos));
    }

    public async Task<Resultado<byte[]>> ExportarZipAsync(long empresa, DateOnly competencia, long usuario, CancellationToken ct = default)
    {
        if (await autorizador.NegarAsync<byte[]>(usuario, empresa, Permissao.FiscalApurar, ct) is { } negado) return negado;
        var evs = await ListarEventosAsync(empresa, competencia, usuario, ct);
        if (!evs.Sucesso) return Resultado<byte[]>.Falha(evs.Erros);
        if (evs.Valor!.Count == 0) return Resultado<byte[]>.Falha($"Gere os eventos da EFD-Reinf de {competencia:MM/yyyy} antes de exportar.");

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var e in evs.Valor)
            {
                var entry = zip.CreateEntry($"{e.Tipo}_{e.Competencia:yyyyMM}_{e.Referencia}.xml");
                await using var s = entry.Open();
                var bytes = Encoding.UTF8.GetBytes(e.Xml);
                await s.WriteAsync(bytes, ct);
            }

        await using var cmd = ds.CreateCommand("UPDATE fiscal.reinf_evento SET status = 'EXPORTADO' WHERE empresa_id = @e AND competencia = @c AND status = 'GERADO'")
            .Com("e", empresa).Com("c", Mes(competencia));
        await cmd.ExecuteNonQueryAsync(ct);
        return Resultado<byte[]>.Ok(ms.ToArray());
    }
}
