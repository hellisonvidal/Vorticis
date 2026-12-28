using Vorticis.Application.Seguranca;
using Vorticis.Domain.Comum;
using Vorticis.Domain.Seguranca;
using Vorticis.Infra.Postgres;

namespace Vorticis.Escritorio;

/// <summary>
/// Módulo Escritório: gerenciador do escritório contábil, com cadastros próprios (clientes e fornecedores do escritório, em
/// escritorio.pessoa), tarefas e prazos, honorários, protocolos, contratos e a carteira de clientes. Nada aqui é compartilhado com os
/// demais módulos: <c>escritorio</c> é a empresa ativa no módulo (o próprio escritório), dona dos dados. Toda operação confere a
/// permissão do usuário (ESCRITORIO_*) nessa empresa.
/// </summary>
public sealed class ServicoEscritorio
{
    private readonly Npgsql.NpgsqlDataSource _ds;
    private readonly BancoModulo _db;
    private readonly Autorizador _autorizador;
    private readonly Vorticis.Application.Cadastros.ServicoEmpresa? _empresas;

    public ServicoEscritorio(Npgsql.NpgsqlDataSource ds, Autorizador autorizador, Vorticis.Application.Cadastros.ServicoEmpresa? empresas = null)
        => (_ds, _db, _autorizador, _empresas) = (ds, new BancoModulo(ds), autorizador, empresas);

    private Task<string?> NegarAsync(long usuario, long escritorio, Permissao p, CancellationToken ct) => _autorizador.VerificarAsync(usuario, escritorio, p, ct);

    private Task<bool> PodeVerAsync(long usuario, long escritorio, CancellationToken ct) => _autorizador.PodeVerEscritorioAsync(usuario, escritorio, ct);

    private static async Task<Resultado<T>> Tentar<T>(Func<Task<T>> acao)
    {
        try { return Resultado<T>.Ok(await acao()); }
        catch (ViolacaoRegraException ex) { return Resultado<T>.Falha(ex.Message); }
    }

    // ------------------------------------------------------------------ clientes e fornecedores do escritório

    public async Task<List<PessoaEscritorio>> ListarPessoasAsync(long escritorio, long usuarioId, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT p.id, p.codigo, p.cliente, p.fornecedor, p.nome, p.documento, p.regime, p.contato, p.email, p.telefone, p.endereco, p.municipio, p.uf, p.ativo,
                       p.observacao, p.nome_fantasia, p.natureza_juridica, p.cnae, p.inscricao_estadual, p.data_inicio_atividades, p.cep, p.logradouro, p.numero,
                       p.complemento, p.bairro, p.cod_municipio_ibge, p.empresa_vinculada_id,
                       (CASE WHEN e.modulo_contabil THEN 1 ELSE 0 END) | (CASE WHEN e.modulo_fiscal THEN 2 ELSE 0 END) | (CASE WHEN e.modulo_folha THEN 4 ELSE 0 END)
                     | (CASE WHEN e.modulo_erp THEN 16 ELSE 0 END) | (CASE WHEN e.modulo_condominio THEN 32 ELSE 0 END)
                     | (CASE WHEN e.modulo_frota THEN 64 ELSE 0 END)
                  FROM escritorio.pessoa p LEFT JOIN core.empresa e ON e.id = p.empresa_vinculada_id
                 WHERE p.empresa_id = @e ORDER BY p.codigo
                """, r => new PessoaEscritorio(r.GetInt64(0), r.GetInt32(1), r.GetBoolean(2), r.GetBoolean(3), r.GetString(4), r.Texto(5), r.Texto(6), r.Texto(7),
                                               r.Texto(8), r.Texto(9), r.Texto(10), r.Texto(11), r.Texto(12)?.Trim(), r.GetBoolean(13), r.Texto(14),
                                               r.Texto(15), r.Texto(16)?.Trim(), r.Texto(17)?.Trim(), r.Texto(18), r.Data(19), r.Texto(20)?.Trim(), r.Texto(21), r.Texto(22),
                                               r.Texto(23), r.Texto(24), r.Texto(25)?.Trim(), r.IsDBNull(26) ? null : r.GetInt64(26),
                                               (Vorticis.Application.Cadastros.ModulosEmpresa)(r.IsDBNull(27) ? 0 : r.GetInt32(27))),
                ct, ("e", escritorio))
            : [];

    public async Task<Resultado<long>> GravarPessoaAsync(long escritorio, PessoaEscritorio p, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado<long>.Falha(negado);
        static string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        static string? D(string? s) => N(new string((s ?? "").Where(char.IsAsciiDigit).ToArray()));
        p = p with
        {
            Nome = p.Nome?.Trim() ?? "", Documento = D(p.Documento), Regime = N(p.Regime), Contato = N(p.Contato),
            Email = N(p.Email), Telefone = N(p.Telefone), Endereco = N(p.Endereco), Municipio = N(p.Municipio), Uf = N(p.Uf)?.ToUpperInvariant(), Observacao = N(p.Observacao),
            NomeFantasia = N(p.NomeFantasia), NaturezaJuridica = D(p.NaturezaJuridica), Cnae = D(p.Cnae), InscricaoEstadual = N(p.InscricaoEstadual)?.ToUpperInvariant(),
            Cep = D(p.Cep), Logradouro = N(p.Logradouro), Numero = N(p.Numero), Complemento = N(p.Complemento), Bairro = N(p.Bairro), CodMunicipioIbge = D(p.CodMunicipioIbge),
        };
        // endereço de uma linha (relatórios e contratos) montado do endereço completo, quando informado
        if (p.Logradouro is not null)
            p = p with { Endereco = string.Join(", ", new[] { p.Logradouro, p.Numero, p.Complemento, p.Bairro }.Where(x => !string.IsNullOrWhiteSpace(x))) };
        var erros = RegrasEscritorio.Validar(p).Concat(RegrasEscritorio.ValidarParaModulos(p)).ToList();
        if (p.Modulos != Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum && !p.Cliente) erros.Add("Só clientes são cadastrados nos módulos.");
        if (erros.Count > 0) return Resultado<long>.Falha(erros);
        (string, object?)[] campos =
        [
            ("e", escritorio), ("id", p.Id), ("cod", p.Codigo), ("cli", p.Cliente), ("for", p.Fornecedor), ("nome", p.Nome), ("doc", p.Documento), ("reg", p.Regime),
            ("con", p.Contato), ("email", p.Email), ("tel", p.Telefone), ("end", p.Endereco), ("mun", p.Municipio), ("uf", p.Uf), ("at", p.Ativo), ("obs", p.Observacao),
            ("fan", p.NomeFantasia), ("nat", p.NaturezaJuridica), ("cnae", p.Cnae), ("ie", p.InscricaoEstadual), ("ini", p.InicioAtividades), ("cep", p.Cep),
            ("lgr", p.Logradouro), ("num", p.Numero), ("cpl", p.Complemento), ("bai", p.Bairro), ("ibge", p.CodMunicipioIbge),
        ];
        var gravado = await Tentar(async () => p.Id == 0
            ? await _db.EscalarAsync<long>("""
                INSERT INTO escritorio.pessoa (empresa_id, codigo, cliente, fornecedor, nome, documento, regime, contato, email, telefone, endereco, municipio, uf, ativo, observacao,
                                               nome_fantasia, natureza_juridica, cnae, inscricao_estadual, data_inicio_atividades, cep, logradouro, numero, complemento, bairro,
                                               cod_municipio_ibge)
                VALUES (@e, @cod, @cli, @for, @nome, @doc, @reg, @con, @email, @tel, @end, @mun, @uf, @at, @obs, @fan, @nat, @cnae, @ie, @ini, @cep, @lgr, @num, @cpl, @bai, @ibge)
                RETURNING id
                """, ct, campos)
            : await _db.EscalarAsync<long?>("""
                UPDATE escritorio.pessoa SET cliente = @cli, fornecedor = @for, nome = @nome, documento = @doc, regime = @reg, contato = @con, email = @email,
                       telefone = @tel, endereco = @end, municipio = @mun, uf = @uf, ativo = @at, observacao = @obs, nome_fantasia = @fan, natureza_juridica = @nat,
                       cnae = @cnae, inscricao_estadual = @ie, data_inicio_atividades = @ini, cep = @cep, logradouro = @lgr, numero = @num, complemento = @cpl,
                       bairro = @bai, cod_municipio_ibge = @ibge
                 WHERE id = @id AND empresa_id = @e RETURNING id
                """, ct, campos) ?? throw new ViolacaoRegraException("Cadastro não encontrado."));
        if (!gravado.Sucesso || p.Modulos == Vorticis.Application.Cadastros.ModulosEmpresa.Nenhum) return gravado;
        var sinc = await SincronizarEmpresaAsync(escritorio, p with { Id = gravado.Valor }, usuarioId, ct);
        return sinc.Sucesso ? gravado
             : Resultado<long>.Falha(sinc.Erros.Prepend("O cliente foi gravado no Escritório, mas não foi cadastrado nos módulos:").ToList());
    }

    /// <summary>
    /// Cadastra (ou atualiza) o cliente como empresa nos módulos do contrato: cria a empresa com os dados do cliente ou, se já existe uma
    /// com o mesmo CNPJ (ou já vinculada), atualiza os dados e os módulos. Só o administrador cria empresas, como no cadastro de empresas.
    /// </summary>
    private async Task<Resultado> SincronizarEmpresaAsync(long escritorio, PessoaEscritorio p, long usuarioId, CancellationToken ct)
    {
        if (_empresas is null) return Resultado.Falha("Cadastro de empresas indisponível.");
        if (!(await _autorizador.ObterAsync(usuarioId, escritorio, ct)).Administrador)
            return Resultado.Falha("Só o administrador cadastra empresas nos módulos (Contábil, Fiscal, Folha, Condomínio, Gerencial).");
        var regime = RegrasEscritorio.RegimeDe(p.Regime)!.Value;
        var complemento = new Vorticis.Application.Cadastros.ComplementoEmpresa(p.Cep, p.Logradouro, p.Numero, p.Complemento, p.Bairro, p.Municipio, p.Email, p.Telefone,
                                                                              FonteDados: "Cadastro de clientes do Escritório");
        var vinculada = p.EmpresaVinculadaId
            ?? await _db.EscalarAsync<long?>("SELECT id FROM core.empresa WHERE cnpj = @c AND NOT escritorio_proprio", ct, ("c", p.Documento));
        if (vinculada is { } id && await _empresas.ObterAsync(id, ct) is { } atual)
        {
            // o cliente do próprio escritório: a empresa é a do escritório, que continua no módulo Escritório
            var modulos = id == escritorio ? p.Modulos | Vorticis.Application.Cadastros.ModulosEmpresa.Escritorio : p.Modulos;
            var r = await _empresas.AlterarAsync(new Vorticis.Application.Cadastros.AlteracaoEmpresa(id, p.Nome, p.NomeFantasia, p.NaturezaJuridica!, p.Cnae!, p.Uf!,
                p.CodMunicipioIbge!, p.InicioAtividades!.Value, p.InscricaoEstadual, complemento, atual.Nire, modulos), ct);
            if (!r.Sucesso) return r;
        }
        else
        {
            var r = await _empresas.CadastrarAsync(new Vorticis.Application.Cadastros.NovaEmpresa(p.Documento!, p.Nome, p.NomeFantasia, p.NaturezaJuridica!, p.Cnae!, p.Uf!,
                p.CodMunicipioIbge!, p.InicioAtividades!.Value, regime, Math.Max(p.InicioAtividades.Value.Year, DateTime.Today.Year),
                ImportarPlanoModelo: p.Modulos.HasFlag(Vorticis.Application.Cadastros.ModulosEmpresa.Contabil), Complemento: complemento,
                InscricaoEstadual: p.InscricaoEstadual, Modulos: p.Modulos), ct);
            if (!r.Sucesso) return Resultado.Falha(r.Erros);
            vinculada = r.Valor;
        }
        await _db.ExecutarAsync("UPDATE escritorio.pessoa SET empresa_vinculada_id = @v WHERE id = @id AND empresa_id = @e", ct,
                                ("v", vinculada), ("id", p.Id), ("e", escritorio));
        return Resultado.Ok();
    }

    public async Task<Resultado> ExcluirPessoaAsync(long escritorio, long id, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado.Falha(negado);
        if (await _db.EscalarAsync<bool>("SELECT EXISTS (SELECT 1 FROM escritorio.pessoa WHERE id = @id AND empresa_id = @e AND empresa_vinculada_id = @e)", ct,
                                         ("id", id), ("e", escritorio)))
            return Resultado.Falha("O próprio escritório é o cliente 0001 e não pode ser excluído; para não usá-lo, desmarque Ativo.");
        var r = await Tentar(() => _db.ExecutarAsync("DELETE FROM escritorio.pessoa WHERE id = @id AND empresa_id = @e", ct, ("id", id), ("e", escritorio)));
        return r.Sucesso ? Resultado.Ok() : Resultado.Falha("O cadastro tem tarefas, honorários, protocolos ou contratos: desmarque Ativo em vez de excluir.");
    }

    // ------------------------------------------------------------------ tarefas

    /// <summary>Tarefas do escritório (de um cliente ou de todos), opcionalmente só as em aberto.</summary>
    public async Task<List<Tarefa>> ListarTarefasAsync(long escritorio, long? pessoaId, bool somenteAbertas, long usuarioId, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT t.id, t.empresa_id, t.pessoa_id, t.titulo, t.descricao, t.vencimento, t.responsavel_id, t.prioridade, t.situacao, t.recorrencia,
                       p.nome, u.nome, t.concluida_em
                  FROM escritorio.tarefa t LEFT JOIN escritorio.pessoa p ON p.id = t.pessoa_id LEFT JOIN core.usuario u ON u.id = t.responsavel_id
                 WHERE t.empresa_id = @e AND (@p::bigint IS NULL OR t.pessoa_id = @p) AND (NOT @a OR t.situacao IN ('PENDENTE', 'ANDAMENTO'))
                 ORDER BY t.situacao IN ('CONCLUIDA', 'CANCELADA'), t.vencimento, t.prioridade, p.nome
                """, r => new Tarefa(r.GetInt64(0), r.GetInt64(1), r.Id(2), r.GetString(3), r.Texto(4), r.GetFieldValue<DateOnly>(5), r.Id(6), r.GetInt16(7),
                                     RegrasEscritorio.SituacaoTarefaDe(r.GetString(8)), RegrasEscritorio.RecorrenciaDe(r.GetString(9)), r.Texto(10), r.Texto(11),
                                     r.IsDBNull(12) ? null : r.GetFieldValue<DateTimeOffset>(12)),
                ct, ("e", escritorio), ("p", pessoaId), ("a", somenteAbertas))
            : [];

    public Task<List<(long Id, string Nome)>> ListarUsuariosAsync(CancellationToken ct = default)
        => _db.ListarAsync("SELECT id, nome FROM core.usuario WHERE ativo ORDER BY nome", r => (r.GetInt64(0), r.GetString(1)), ct);

    public async Task<Resultado<long>> GravarTarefaAsync(Tarefa t, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, t.EmpresaId, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado<long>.Falha(negado);
        if (string.IsNullOrWhiteSpace(t.Titulo)) return Resultado<long>.Falha("Informe o título da tarefa.");
        if (t.PessoaId is { } pid && !await DoEscritorioAsync(t.EmpresaId, pid, ct)) return Resultado<long>.Falha("Cliente não encontrado no cadastro do escritório.");
        (string, object?)[] campos =
        [
            ("id", t.Id), ("e", t.EmpresaId), ("p", t.PessoaId), ("t", t.Titulo.Trim()), ("d", t.Descricao), ("v", t.Vencimento), ("r", t.ResponsavelId),
            ("pr", (short)t.Prioridade), ("s", t.Situacao.Sql()), ("rec", t.Recorrencia.Sql()),
        ];
        return await Tentar(async () => t.Id == 0
            ? await _db.EscalarAsync<long>("""
                INSERT INTO escritorio.tarefa (empresa_id, pessoa_id, titulo, descricao, vencimento, responsavel_id, prioridade, situacao, recorrencia)
                VALUES (@e, @p, @t, @d, @v, @r, @pr, @s, @rec) RETURNING id
                """, ct, campos)
            : await _db.EscalarAsync<long?>("""
                UPDATE escritorio.tarefa SET pessoa_id = @p, titulo = @t, descricao = @d, vencimento = @v, responsavel_id = @r, prioridade = @pr, situacao = @s, recorrencia = @rec
                 WHERE id = @id AND empresa_id = @e RETURNING id
                """, ct, campos) ?? throw new ViolacaoRegraException("Tarefa não encontrada."));
    }

    private async Task<bool> DoEscritorioAsync(long escritorio, long pessoaId, CancellationToken ct)
        => await _db.EscalarAsync<long?>("SELECT id FROM escritorio.pessoa WHERE id = @p AND empresa_id = @e", ct, ("p", pessoaId), ("e", escritorio)) is not null;

    /// <summary>Conclui a tarefa; se for recorrente, cria a próxima (mesmo título e responsável, novo vencimento) e devolve o id dela.</summary>
    public async Task<Resultado<long?>> ConcluirTarefaAsync(Tarefa t, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, t.EmpresaId, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado<long?>.Falha(negado);
        if (t.Situacao is SituacaoTarefa.Concluida or SituacaoTarefa.Cancelada) return Resultado<long?>.Falha("A tarefa já está encerrada.");
        await _db.ExecutarAsync("UPDATE escritorio.tarefa SET situacao = 'CONCLUIDA', concluida_em = now(), concluida_por = @u WHERE id = @id AND empresa_id = @e",
                                ct, ("u", usuarioId), ("id", t.Id), ("e", t.EmpresaId));
        if (RegrasEscritorio.Proxima(t.Vencimento, t.Recorrencia) is not { } prox) return Resultado<long?>.Ok(null);
        var nova = await GravarTarefaAsync(t with { Id = 0, Vencimento = prox, Situacao = SituacaoTarefa.Pendente }, usuarioId, ct);
        return nova.Sucesso ? Resultado<long?>.Ok(nova.Valor) : Resultado<long?>.Falha(nova.Erros);
    }

    /// <summary>
    /// Tarefas do cliente a partir do calendário de obrigações da empresa dele (só as ainda não cumpridas): uma por obrigação e competência,
    /// sem repetir a que já existe (mesmo cliente, título e vencimento). Devolve quantas criou.
    /// </summary>
    public async Task<Resultado<int>> GerarTarefasDeObrigacoesAsync(long escritorio, long pessoaId, IEnumerable<Vorticis.Application.Obrigacoes.ItemObrigacao> obrigacoes,
                                                                    long? responsavelId, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado<int>.Falha(negado);
        var existentes = (await ListarTarefasAsync(escritorio, pessoaId, false, usuarioId, ct)).Select(t => (t.Titulo, t.Vencimento)).ToHashSet();
        var n = 0;
        foreach (var o in RegrasEscritorio.TarefasDeObrigacoes(obrigacoes))
        {
            if (!existentes.Add((o.Titulo, o.Vencimento))) continue;
            var r = await GravarTarefaAsync(new Tarefa(0, escritorio, pessoaId, o.Titulo, o.Descricao, o.Vencimento, responsavelId, 1, SituacaoTarefa.Pendente,
                                                       Recorrencia.Nenhuma), usuarioId, ct);
            if (!r.Sucesso) return Resultado<int>.Falha(r.Erros);
            n++;
        }
        return Resultado<int>.Ok(n);
    }

    public async Task<Resultado> ExcluirTarefaAsync(long escritorio, long id, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado.Falha(negado);
        await _db.ExecutarAsync("DELETE FROM escritorio.tarefa WHERE id = @id AND empresa_id = @e", ct, ("id", id), ("e", escritorio));
        return Resultado.Ok();
    }

    // ------------------------------------------------------------------ honorários

    public async Task<List<ContratoHonorario>> ListarHonorariosAsync(long escritorio, long usuarioId, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT c.id, c.pessoa_id, c.valor, c.dia_vencimento, c.inicio, c.fim, c.indice_reajuste, c.observacao, p.nome, c.periodicidade
                  FROM escritorio.honorario_contrato c JOIN escritorio.pessoa p ON p.id = c.pessoa_id
                 WHERE p.empresa_id = @e ORDER BY p.nome
                """, r => new ContratoHonorario(r.GetInt64(0), r.GetInt64(1), r.GetDecimal(2), r.GetInt16(3), r.GetFieldValue<DateOnly>(4), r.Data(5),
                                                r.GetString(6), r.Texto(7), r.GetString(8), RegrasEscritorio.PeriodicidadeHonorarioDe(r.GetString(9))),
                ct, ("e", escritorio))
            : [];

    public async Task<Resultado> GravarHonorarioAsync(long escritorio, ContratoHonorario c, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado.Falha(negado);
        var erros = new List<string>();
        if (!await DoEscritorioAsync(escritorio, c.PessoaId, ct)) erros.Add("Escolha o cliente.");
        if (c.Valor <= 0) erros.Add("Informe o valor do honorário.");
        if (c.DiaVencimento is < 1 or > 31) erros.Add("Dia de vencimento: de 1 a 31.");
        if (c.Fim is { } f && f < c.Inicio) erros.Add("O fim do contrato não pode ser anterior ao início.");
        if (erros.Count > 0) return Resultado.Falha(erros);
        var r = await Tentar(() => _db.ExecutarAsync("""
            INSERT INTO escritorio.honorario_contrato (empresa_id, pessoa_id, valor, dia_vencimento, inicio, fim, indice_reajuste, observacao, periodicidade)
            VALUES (@e, @p, @v, @d, @i, @f, @ind, @o, @per)
            ON CONFLICT (pessoa_id) DO UPDATE SET valor = EXCLUDED.valor, dia_vencimento = EXCLUDED.dia_vencimento, inicio = EXCLUDED.inicio,
                   fim = EXCLUDED.fim, indice_reajuste = EXCLUDED.indice_reajuste, observacao = EXCLUDED.observacao, periodicidade = EXCLUDED.periodicidade
            """, ct, ("e", escritorio), ("p", c.PessoaId), ("v", c.Valor), ("d", (short)c.DiaVencimento), ("i", c.Inicio), ("f", c.Fim), ("ind", c.IndiceReajuste),
            ("o", c.Observacao), ("per", c.Periodicidade.Sql())));
        return r.Sucesso ? Resultado.Ok() : Resultado.Falha(r.Erros);
    }

    /// <summary>Tira o honorário do contrato do cliente (as cobranças já lançadas continuam).</summary>
    /// <summary>
    /// Reajuste anual do honorário do cliente pelo percentual do índice (acumulado em 12 meses): atualiza o valor do honorário (aba Contrato),
    /// dos contratos ativos do Gerador de contratos e das cobranças de honorário em aberto com vencimento a partir de <paramref name="aPartirDe"/>.
    /// </summary>
    public async Task<Resultado<(decimal? NovoValor, int Cobrancas)>> ReajustarHonorariosAsync(long escritorio, long pessoaId, decimal percentual, DateOnly aPartirDe,
                                                                                             string indice, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<(decimal?, int)>.Falha(negado);
        if (percentual == 0 || percentual is < -50 or > 100) return Resultado<(decimal?, int)>.Falha("Informe o percentual do reajuste (por exemplo, 4,83).");
        if (!await DoEscritorioAsync(escritorio, pessoaId, ct)) return Resultado<(decimal?, int)>.Falha("Cliente não encontrado no cadastro do escritório.");
        var fator = 1 + percentual / 100m;
        var nota = $"Reajuste de {percentual.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}% ({indice}) a partir de {aPartirDe:dd/MM/yyyy}.";
        var novo = await _db.EscalarAsync<decimal?>("""
            UPDATE escritorio.honorario_contrato SET valor = round(valor * @f, 2), observacao = left(concat_ws(' ', NULLIF(observacao, ''), @n), 500)
             WHERE empresa_id = @e AND pessoa_id = @p RETURNING valor
            """, ct, ("f", fator), ("n", nota), ("e", escritorio), ("p", pessoaId));
        await _db.ExecutarAsync("UPDATE escritorio.contrato SET valor = round(valor * @f, 2) WHERE empresa_id = @e AND pessoa_id = @p AND situacao = 'ATIVO'",
                                ct, ("f", fator), ("e", escritorio), ("p", pessoaId));
        var n = await _db.ExecutarAsync("""
            UPDATE escritorio.honorario_cobranca SET valor = round(valor * @f, 2)
             WHERE empresa_id = @e AND pessoa_id = @p AND tipo = 'HONORARIO' AND situacao = 'ABERTA' AND vencimento >= @d
            """, ct, ("f", fator), ("e", escritorio), ("p", pessoaId), ("d", aPartirDe));
        return Resultado<(decimal?, int)>.Ok((novo, n));
    }

    public async Task<Resultado> ExcluirHonorarioAsync(long escritorio, long pessoa, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado.Falha(negado);
        await _db.ExecutarAsync("DELETE FROM escritorio.honorario_contrato WHERE pessoa_id = @p AND empresa_id = @e", ct, ("p", pessoa), ("e", escritorio));
        return Resultado.Ok();
    }

    /// <summary>
    /// Financeiro › Honorários: lança as cobranças (parcelas de um honorário ou uma cobrança avulsa) de uma vez. Recusa tudo se o cliente
    /// já tem honorário em alguma das competências (as avulsas podem ser várias no mesmo mês).
    /// </summary>
    public async Task<Resultado<int>> LancarCobrancasAsync(long escritorio, IReadOnlyList<CobrancaHonorario> novas, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        if (novas.Count == 0) return Resultado<int>.Falha("Nada a lançar.");
        var erros = new List<string>();
        if (novas.Select(n => n.PessoaId).Distinct().Count() != 1 || !await DoEscritorioAsync(escritorio, novas[0].PessoaId, ct)) erros.Add("Escolha o cliente.");
        if (novas.Any(n => n.Valor <= 0)) erros.Add("Informe o valor (maior que zero).");
        if (novas.Any(n => n.Tipo == TipoCobranca.Avulsa && string.IsNullOrWhiteSpace(n.Descricao))) erros.Add("Informe a descrição da cobrança avulsa (o serviço cobrado).");
        if (erros.Count > 0) return Resultado<int>.Falha(erros);
        var honorarios = novas.Where(n => n.Tipo == TipoCobranca.Honorario).Select(n => RegrasEscritorio.Mes(n.Competencia)).ToArray();
        if (honorarios.Length > 0)
        {
            var ja = await _db.ListarAsync("""
                SELECT competencia FROM escritorio.honorario_cobranca
                 WHERE empresa_id = @e AND pessoa_id = @p AND tipo = 'HONORARIO' AND situacao <> 'CANCELADA' AND competencia = ANY(@c) ORDER BY competencia
                """, r => r.GetFieldValue<DateOnly>(0), ct, ("e", escritorio), ("p", novas[0].PessoaId), ("c", honorarios));
            if (ja.Count > 0)
                return Resultado<int>.Falha($"O cliente já tem honorário lançado em {string.Join(", ", ja.Select(d => d.ToString("MM/yyyy")))}. "
                                            + "Escolha outra competência, menos parcelas ou lance como cobrança avulsa.");
        }
        // à vista: a cobrança já entra recebida (data do pagamento = vencimento)
        var n = await _db.ExecutarAsync("""
            INSERT INTO escritorio.honorario_cobranca (empresa_id, pessoa_id, competencia, valor, vencimento, tipo, descricao, parcela, parcelas,
                                                       situacao, recebido_em, valor_recebido, observacao_baixa, contrato_id)
            SELECT @e, @p, x.c, x.v, x.venc, x.t, NULLIF(x.d, ''), x.n, x.tot,
                   CASE WHEN x.pago IS NULL THEN 'ABERTA' ELSE 'RECEBIDA' END, x.pago, CASE WHEN x.pago IS NULL THEN NULL ELSE x.v END, NULLIF(x.o, ''),
                   (SELECT k.id FROM escritorio.contrato k WHERE k.id = x.k AND k.empresa_id = @e AND k.pessoa_id = @p)
              FROM unnest(@comp::date[], @val::numeric[], @vencs::date[], @tipos::varchar[], @descs::varchar[], @ns::smallint[], @tots::smallint[],
                          @pagos::date[], @obs::varchar[], @ks::bigint[])
                   AS x(c, v, venc, t, d, n, tot, pago, o, k)
            """, ct, ("e", escritorio), ("p", novas[0].PessoaId),
            ("pagos", novas.Select(x => x.Situacao == SituacaoCobranca.Recebida ? x.RecebidoEm : null).ToArray()),
            ("obs", novas.Select(x => x.Situacao == SituacaoCobranca.Recebida ? x.ObservacaoBaixa ?? "" : "").ToArray()),
            ("ks", novas.Select(x => x.ContratoId).ToArray()),
            ("comp", novas.Select(x => RegrasEscritorio.Mes(x.Competencia)).ToArray()), ("val", novas.Select(x => x.Valor).ToArray()),
            ("vencs", novas.Select(x => x.Vencimento).ToArray()), ("tipos", novas.Select(x => x.Tipo.Sql()).ToArray()),
            ("descs", novas.Select(x => x.Descricao?.Trim() ?? "").ToArray()), ("ns", novas.Select(x => (short?)x.Parcela).ToArray()),
            ("tots", novas.Select(x => (short?)x.Parcelas).ToArray()));
        return Resultado<int>.Ok(n);
    }

    /// <summary>Exclui a cobrança em aberto ou cancelada (a recebida precisa ter a baixa estornada antes).</summary>
    public async Task<Resultado> ExcluirCobrancaAsync(long escritorio, CobrancaHonorario c, long usuarioId, CancellationToken ct = default)
    {
        if (c.Situacao == SituacaoCobranca.Recebida) return Resultado.Falha("A cobrança já foi baixada: estorne a baixa antes de excluir.");
        var r = await ExcluirCobrancasAsync(escritorio, [c.Id], usuarioId, ct);
        return r.Sucesso ? Resultado.Ok() : Resultado.Falha(r.Erros);
    }

    /// <summary>Exclui de uma vez as cobranças escolhidas que não estejam recebidas; devolve quantas saíram.</summary>
    public async Task<Resultado<int>> ExcluirCobrancasAsync(long escritorio, IReadOnlyCollection<long> ids, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        if (ids.Count == 0) return Resultado<int>.Ok(0);
        var n = await _db.ExecutarAsync("DELETE FROM escritorio.honorario_cobranca WHERE id = ANY(@ids) AND empresa_id = @e AND situacao <> 'RECEBIDA'",
                                        ct, ("ids", ids.ToArray()), ("e", escritorio));
        return Resultado<int>.Ok(n);
    }

    /// <summary>Altera competência, vencimento, valor e descrição de uma cobrança em aberto (a recebida precisa ter a baixa estornada antes).</summary>
    public async Task<Resultado> AlterarCobrancaAsync(long escritorio, CobrancaHonorario c, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado.Falha(negado);
        var erros = new List<string>();
        if (c.Valor <= 0) erros.Add("Informe o valor (maior que zero).");
        if (c.Tipo == TipoCobranca.Avulsa && string.IsNullOrWhiteSpace(c.Descricao)) erros.Add("Informe a descrição da cobrança avulsa (o serviço cobrado).");
        if (erros.Count > 0) return Resultado.Falha(erros);
        var comp = RegrasEscritorio.Mes(c.Competencia);
        if (c.Tipo == TipoCobranca.Honorario && await _db.EscalarAsync<long?>("""
                SELECT id FROM escritorio.honorario_cobranca
                 WHERE empresa_id = @e AND pessoa_id = @p AND tipo = 'HONORARIO' AND situacao <> 'CANCELADA' AND competencia = @c AND id <> @id LIMIT 1
                """, ct, ("e", escritorio), ("p", c.PessoaId), ("c", comp), ("id", c.Id)) is not null)
            return Resultado.Falha($"O cliente já tem outro honorário em {comp:MM/yyyy}. Escolha outra competência.");
        var n = await _db.ExecutarAsync("""
            UPDATE escritorio.honorario_cobranca SET competencia = @c, vencimento = @v, valor = @valor, descricao = NULLIF(@d, '')
             WHERE id = @id AND empresa_id = @e AND situacao = 'ABERTA'
            """, ct, ("c", comp), ("v", c.Vencimento), ("valor", c.Valor), ("d", c.Descricao?.Trim() ?? ""), ("id", c.Id), ("e", escritorio));
        return n == 1 ? Resultado.Ok() : Resultado.Falha("Só cobranças em aberto podem ser alteradas: estorne a baixa antes.");
    }

    /// <summary>
    /// Cobranças do escritório: por competência (uma ou de <paramref name="competencia"/> a <paramref name="ate"/>) e/ou pelo vencimento entre
    /// <paramref name="vencimentoDe"/> e <paramref name="vencimentoAte"/> (datas).
    /// </summary>
    public async Task<List<CobrancaHonorario>> ListarCobrancasAsync(long escritorio, DateOnly? competencia, bool somenteAbertas, long usuarioId, CancellationToken ct = default,
                                                                    DateOnly? ate = null, DateOnly? vencimentoDe = null, DateOnly? vencimentoAte = null, long? pessoa = null)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT c.id, c.pessoa_id, c.competencia, c.valor, c.vencimento, c.situacao, c.recebido_em, c.valor_recebido, p.nome,
                       c.tipo, c.descricao, c.parcela, c.parcelas, c.observacao_baixa, c.contrato_id, c.juros, c.multa
                  FROM escritorio.honorario_cobranca c JOIN escritorio.pessoa p ON p.id = c.pessoa_id
                 WHERE p.empresa_id = @e AND (@c::date IS NULL OR (CASE WHEN @ate::date IS NULL THEN c.competencia = @c ELSE c.competencia BETWEEN @c AND @ate END))
                   AND (NOT @a OR c.situacao = 'ABERTA')
                   AND (@vd::date IS NULL OR c.vencimento >= @vd) AND (@va::date IS NULL OR c.vencimento <= @va)
                   AND (@pes::bigint IS NULL OR c.pessoa_id = @pes)
                 ORDER BY c.vencimento, p.nome
                """, r => new CobrancaHonorario(r.GetInt64(0), r.GetInt64(1), r.GetFieldValue<DateOnly>(2), r.GetDecimal(3), r.GetFieldValue<DateOnly>(4),
                                                RegrasEscritorio.SituacaoCobrancaDe(r.GetString(5)), r.Data(6), r.Valor(7), r.GetString(8),
                                                RegrasEscritorio.TipoCobrancaDe(r.GetString(9)), r.Texto(10), r.IsDBNull(11) ? null : r.GetInt16(11),
                                                r.IsDBNull(12) ? null : r.GetInt16(12), r.Texto(13), r.IsDBNull(14) ? null : r.GetInt64(14),
                                                r.GetDecimal(15), r.GetDecimal(16)),
                ct, ("e", escritorio), ("c", competencia is { } d ? RegrasEscritorio.Mes(d) : null), ("ate", ate is { } x ? RegrasEscritorio.Mes(x) : null), ("a", somenteAbertas),
                ("vd", vencimentoDe), ("va", vencimentoAte), ("pes", pessoa))
            : [];

    /// <summary>Gera as cobranças da competência para todos os contratos de honorários vigentes; devolve quantas foram geradas.</summary>
    public async Task<Resultado<int>> GerarCobrancasAsync(long escritorio, DateOnly competencia, long usuarioId, CancellationToken ct = default,
                                                          bool vencimentoNoMesSeguinte = false)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        competencia = RegrasEscritorio.Mes(competencia);
        var contratos = await ListarHonorariosAsync(escritorio, usuarioId, ct);
        if (contratos.Count == 0) return Resultado<int>.Falha("Nenhum contrato de honorários cadastrado.");
        var ja = (await ListarCobrancasAsync(escritorio, competencia, false, usuarioId, ct))
                 .Where(c => c.Tipo == TipoCobranca.Honorario && c.Situacao != SituacaoCobranca.Cancelada).Select(c => c.PessoaId).ToHashSet();
        var novas = RegrasEscritorio.GerarCobrancas(contratos, competencia, ja, vencimentoNoMesSeguinte);
        foreach (var n in novas)
            await _db.ExecutarAsync("""
                INSERT INTO escritorio.honorario_cobranca (empresa_id, pessoa_id, competencia, valor, vencimento, descricao)
                VALUES (@e, @p, @c, @v, @venc, @d) ON CONFLICT DO NOTHING
                """, ct, ("e", escritorio), ("p", n.PessoaId), ("c", n.Competencia), ("v", n.Valor), ("venc", n.Vencimento), ("d", n.Descricao));
        return Resultado<int>.Ok(novas.Count);
    }

    public async Task<Resultado> ReceberAsync(long escritorio, CobrancaHonorario c, DateOnly data, decimal valor, long usuarioId, CancellationToken ct = default,
                                              string? observacao = null, decimal juros = 0m, decimal multa = 0m)
    {
        var r = await ReceberLoteAsync(escritorio, [c], data, valor, usuarioId, ct, observacao, juros, multa);
        return r.Sucesso ? Resultado.Ok() : Resultado.Falha(r.Erros);
    }

    /// <summary>
    /// Baixa uma ou várias cobranças em aberto de uma vez, rateando eventual valor de juros e multa proporcionalmente entre os títulos.
    /// </summary>
    public async Task<Resultado<int>> ReceberLoteAsync(long escritorio, IReadOnlyList<CobrancaHonorario> cobrancas, DateOnly data, decimal valorTotal, long usuarioId,
                                                       CancellationToken ct = default, string? observacao = null, decimal juros = 0m, decimal multa = 0m)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        if (cobrancas.Count == 0) return Resultado<int>.Falha("Selecione ao menos uma cobrança em aberto.");
        if (cobrancas.Any(c => c.Situacao != SituacaoCobranca.Aberta)) return Resultado<int>.Falha("Só cobranças em aberto podem ser recebidas.");
        if (juros < 0 || multa < 0) return Resultado<int>.Falha("Juros e multa não podem ser negativos.");
        if (valorTotal <= 0) return Resultado<int>.Falha("Informe o valor recebido.");
        var rateio = RegrasEscritorio.RatearBaixa(cobrancas, valorTotal, juros, multa);
        if (rateio.Any(x => x.ValorRecebido <= 0)) return Resultado<int>.Falha("O valor recebido deve ser positivo para todos os títulos selecionados.");
        var n = await _db.ExecutarAsync("""
            UPDATE escritorio.honorario_cobranca AS c
               SET situacao = 'RECEBIDA', recebido_em = @d, valor_recebido = x.v, juros = x.j, multa = x.m, observacao_baixa = NULLIF(@o, '')
              FROM unnest(@ids::bigint[], @vals::numeric[], @juros::numeric[], @multas::numeric[]) AS x(id, v, j, m)
             WHERE c.id = x.id AND c.empresa_id = @e AND c.situacao = 'ABERTA'
            """, ct, ("d", data), ("o", observacao?.Trim() ?? ""), ("e", escritorio),
            ("ids", rateio.Select(x => x.Cobranca.Id).ToArray()),
            ("vals", rateio.Select(x => x.ValorRecebido).ToArray()),
            ("juros", rateio.Select(x => x.Juros).ToArray()),
            ("multas", rateio.Select(x => x.Multa).ToArray()));
        return Resultado<int>.Ok(n);
    }

    /// <summary>
    /// Renegocia uma ou várias cobranças em aberto de um mesmo cliente: cancela os títulos originais (com registro da renegociação)
    /// e gera as novas parcelas com juros, multa e desconto opcionais.
    /// </summary>
    public async Task<Resultado<IReadOnlyList<CobrancaHonorario>>> RenegociarCobrancasAsync(
        long escritorio,
        IReadOnlyList<CobrancaHonorario> cobrancas,
        decimal juros,
        decimal multa,
        decimal desconto,
        int quantidadeParcelas,
        DateOnly primeiroVencimento,
        long usuarioId,
        int intervaloDias = 0,
        string? descricao = null,
        string? observacao = null,
        CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha(negado);
        if (cobrancas.Count == 0) return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("Selecione ao menos uma cobrança em aberto para renegociar.");
        if (cobrancas.Any(c => c.Situacao != SituacaoCobranca.Aberta)) return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("Só cobranças em aberto podem ser renegociadas.");
        if (cobrancas.Select(c => c.PessoaId).Distinct().Count() > 1) return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("Selecione cobranças em aberto de um mesmo cliente para renegociar.");
        if (juros < 0 || multa < 0 || desconto < 0) return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("Juros, multa e desconto não podem ser negativos.");
        if (quantidadeParcelas is < 1 or > 60) return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("Informe de 1 a 60 parcelas para a renegociação.");

        var novas = RegrasEscritorio.RenegociarParcelas(cobrancas, juros, multa, desconto, quantidadeParcelas, primeiroVencimento, intervaloDias, descricao);
        if (novas.Count == 0 || novas.Any(n => n.Valor <= 0))
            return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("O valor de cada parcela renegociada deve ser maior que zero.");

        var obs = $"Renegociada em {DateOnly.FromDateTime(DateTime.Today):dd/MM/yyyy} ({quantidadeParcelas}x)"
                  + (string.IsNullOrWhiteSpace(observacao) ? "" : $" · {observacao.Trim()}");
        if (obs.Length > 200) obs = obs[..200];

        try
        {
            await using var con = await _ds.OpenConnectionAsync(ct);
            await using var tx = await con.BeginTransactionAsync(ct);

            await using (var cmdUpd = new Npgsql.NpgsqlCommand("""
                UPDATE escritorio.honorario_cobranca
                   SET situacao = 'CANCELADA', observacao_baixa = @o
                 WHERE id = ANY(@ids) AND empresa_id = @e AND situacao = 'ABERTA'
                """, con, tx))
            {
                cmdUpd.Parameters.AddWithValue("o", obs);
                cmdUpd.Parameters.AddWithValue("ids", cobrancas.Select(c => c.Id).ToArray());
                cmdUpd.Parameters.AddWithValue("e", escritorio);
                var canceladas = await cmdUpd.ExecuteNonQueryAsync(ct);
                if (canceladas != cobrancas.Count)
                {
                    await tx.RollbackAsync(ct);
                    return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha("Uma ou mais cobranças selecionadas já foram baixadas ou canceladas.");
                }
            }

            await using (var cmdIns = new Npgsql.NpgsqlCommand("""
                INSERT INTO escritorio.honorario_cobranca (empresa_id, pessoa_id, competencia, valor, vencimento, tipo, descricao, parcela, parcelas, situacao)
                SELECT @e, @p, x.c, x.v, x.venc, x.t, NULLIF(x.d, ''), x.n, x.tot, 'ABERTA'
                  FROM unnest(@comp::date[], @val::numeric[], @vencs::date[], @tipos::varchar[], @descs::varchar[], @ns::smallint[], @tots::smallint[])
                       AS x(c, v, venc, t, d, n, tot)
                """, con, tx))
            {
                cmdIns.Parameters.AddWithValue("e", escritorio);
                cmdIns.Parameters.AddWithValue("p", novas[0].PessoaId);
                cmdIns.Parameters.AddWithValue("comp", novas.Select(x => RegrasEscritorio.Mes(x.Competencia)).ToArray());
                cmdIns.Parameters.AddWithValue("val", novas.Select(x => x.Valor).ToArray());
                cmdIns.Parameters.AddWithValue("vencs", novas.Select(x => x.Vencimento).ToArray());
                cmdIns.Parameters.AddWithValue("tipos", novas.Select(x => x.Tipo.Sql()).ToArray());
                cmdIns.Parameters.AddWithValue("descs", novas.Select(x => x.Descricao?.Trim() ?? "").ToArray());
                cmdIns.Parameters.AddWithValue("ns", novas.Select(x => (short?)x.Parcela).ToArray());
                cmdIns.Parameters.AddWithValue("tots", novas.Select(x => (short?)x.Parcelas).ToArray());
                await cmdIns.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
            return Resultado<IReadOnlyList<CobrancaHonorario>>.Ok(novas);
        }
        catch (ViolacaoRegraException ex) { return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha(ex.Message); }
        catch (Npgsql.PostgresException ex) { return Resultado<IReadOnlyList<CobrancaHonorario>>.Falha(ex.MessageText); }
    }

    /// <summary>Volta a cobrança para "em aberto" (estorno do recebimento) ou cancela uma cobrança em aberto.</summary>
    public async Task<Resultado> AlterarSituacaoAsync(long escritorio, CobrancaHonorario c, SituacaoCobranca nova, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado.Falha(negado);
        if (nova == SituacaoCobranca.Recebida) return Resultado.Falha("Use Receber.");
        var r = await Tentar(() => _db.ExecutarAsync("""
            UPDATE escritorio.honorario_cobranca
               SET situacao = @s, recebido_em = NULL, valor_recebido = NULL, juros = 0, multa = 0, observacao_baixa = NULL
             WHERE id = @id AND empresa_id = @e
            """, ct, ("s", nova.Sql()), ("id", c.Id), ("e", escritorio)));
        return r.Sucesso ? Resultado.Ok()
            : Resultado.Falha($"Não foi possível reabrir: o cliente já tem outro honorário em {c.Competencia:MM/yyyy}.");
    }

    // ------------------------------------------------------------------ protocolos

    public async Task<List<Protocolo>> ListarProtocolosAsync(long escritorio, long usuarioId, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT p.id, p.empresa_id, p.pessoa_id, p.numero, p.data, p.tipo, p.documento, p.descricao, p.pessoa, u.nome, c.nome
                  FROM escritorio.protocolo p LEFT JOIN core.usuario u ON u.id = p.usuario_id LEFT JOIN escritorio.pessoa c ON c.id = p.pessoa_id
                 WHERE p.empresa_id = @e ORDER BY p.numero DESC
                """, r => new Protocolo(r.GetInt64(0), r.GetInt64(1), r.Id(2), r.GetInt32(3), r.GetFieldValue<DateOnly>(4),
                                        r.GetString(5) == "ENTREGA" ? TipoProtocolo.Entrega : TipoProtocolo.Recebimento, r.GetString(6), r.Texto(7), r.GetString(8),
                                        r.Texto(9), r.Texto(10)),
                ct, ("e", escritorio))
            : [];

    public async Task<Resultado<int>> IncluirProtocoloAsync(Protocolo p, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, p.EmpresaId, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado<int>.Falha(negado);
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(p.Documento)) erros.Add("Informe o documento.");
        if (string.IsNullOrWhiteSpace(p.Pessoa)) erros.Add(p.Tipo == TipoProtocolo.Entrega ? "Informe quem recebeu." : "Informe quem entregou.");
        if (p.PessoaId is { } pid && !await DoEscritorioAsync(p.EmpresaId, pid, ct)) erros.Add("Cliente não encontrado no cadastro do escritório.");
        if (erros.Count > 0) return Resultado<int>.Falha(erros);
        var numero = await _db.EscalarAsync<int>("""
            INSERT INTO escritorio.protocolo (empresa_id, pessoa_id, numero, data, tipo, documento, descricao, pessoa, usuario_id)
            VALUES (@e, @pid, (SELECT COALESCE(MAX(numero), 0) + 1 FROM escritorio.protocolo WHERE empresa_id = @e), @d, @t, @doc, @desc, @p, @u) RETURNING numero
            """, ct, ("e", p.EmpresaId), ("pid", p.PessoaId), ("d", p.Data), ("t", p.Tipo == TipoProtocolo.Entrega ? "ENTREGA" : "RECEBIMENTO"), ("doc", p.Documento.Trim()),
            ("desc", p.Descricao), ("p", p.Pessoa.Trim()), ("u", usuarioId));
        return Resultado<int>.Ok(numero);
    }

    public async Task<Resultado> ExcluirProtocoloAsync(long escritorio, long id, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioTarefas, ct) is { } negado) return Resultado.Falha(negado);
        await _db.ExecutarAsync("DELETE FROM escritorio.protocolo WHERE id = @id AND empresa_id = @e", ct, ("id", id), ("e", escritorio));
        return Resultado.Ok();
    }

    // ------------------------------------------------------------------ contratos (gerador)

    /// <summary>Dados do escritório (a empresa ativa) para a qualificação no contrato.</summary>
    public async Task<DadosEscritorio> DadosEscritorioAsync(long escritorio, CancellationToken ct = default)
        => (await _db.ListarAsync("""
            SELECT razao_social, btrim(cnpj), concat_ws(', ', NULLIF(logradouro, ''), NULLIF(numero, ''), NULLIF(bairro, '')), municipio, uf FROM core.empresa WHERE id = @e
            """, r => new DadosEscritorio(r.GetString(0), r.GetString(1), r.Texto(2) is { Length: > 0 } e ? e : null, r.Texto(3), r.Texto(4)?.Trim()), ct, ("e", escritorio)))
           .FirstOrDefault() ?? new DadosEscritorio("", "", null, null, null);

    public async Task<List<ContratoEscritorio>> ListarContratosAsync(long escritorio, long usuarioId, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT c.id, c.numero, c.pessoa_id, c.modelo, c.objeto, c.valor, c.periodicidade, c.dia_vencimento, c.inicio, c.fim, c.indice_reajuste, c.foro, c.texto,
                       c.situacao = 'ATIVO', p.nome, c.prazo_meses, c.renovacao_automatica
                  FROM escritorio.contrato c JOIN escritorio.pessoa p ON p.id = c.pessoa_id
                 WHERE c.empresa_id = @e ORDER BY c.numero DESC
                """, r => new ContratoEscritorio(r.GetInt64(0), r.GetInt32(1), r.GetInt64(2), r.GetString(3) == "CLIENTE" ? ModeloContrato.Cliente : ModeloContrato.Fornecedor,
                                                 r.GetString(4), r.GetDecimal(5), RegrasEscritorio.PeriodicidadeDe(r.GetString(6)), r.IsDBNull(7) ? null : r.GetInt16(7),
                                                 r.GetFieldValue<DateOnly>(8), r.Data(9), r.GetString(10), r.Texto(11), r.GetString(12), r.GetBoolean(13), r.GetString(14),
                                                 r.GetInt16(15), r.GetBoolean(16)),
                ct, ("e", escritorio))
            : [];

    /// <summary>Grava o contrato (o número é o próximo do escritório na inclusão) e devolve o número.</summary>
    public async Task<Resultado<int>> GravarContratoAsync(long escritorio, ContratoEscritorio c, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        var erros = RegrasEscritorio.Validar(c).ToList();
        var pessoa = (await ListarPessoasAsync(escritorio, usuarioId, ct)).FirstOrDefault(p => p.Id == c.PessoaId);
        if (c.PessoaId > 0 && pessoa is null) erros.Add("Cadastro não encontrado no escritório.");
        else if (pessoa is not null && (c.Modelo == ModeloContrato.Cliente ? !pessoa.Cliente : !pessoa.Fornecedor))
            erros.Add(c.Modelo == ModeloContrato.Cliente ? $"{pessoa.Nome} não está marcado como cliente." : $"{pessoa.Nome} não está marcado como fornecedor.");
        if (erros.Count > 0) return Resultado<int>.Falha(erros);
        (string, object?)[] campos =
        [
            ("e", escritorio), ("id", c.Id), ("p", c.PessoaId), ("m", c.Modelo == ModeloContrato.Cliente ? "CLIENTE" : "FORNECEDOR"), ("obj", c.Objeto.Trim()), ("v", c.Valor),
            ("per", c.Periodicidade.Sql()), ("dia", c.DiaVencimento is { } d ? (short)d : null), ("i", c.Inicio), ("f", c.Fim), ("ind", c.IndiceReajuste),
            ("foro", string.IsNullOrWhiteSpace(c.Foro) ? null : c.Foro.Trim()), ("txt", c.Texto), ("sit", c.Ativo ? "ATIVO" : "ENCERRADO"),
            ("prazo", (short)Math.Clamp(c.PrazoMeses, 1, 120)), ("renova", c.RenovacaoAutomatica),
        ];
        return await Tentar(async () => c.Id == 0
            ? await _db.EscalarAsync<int>("""
                INSERT INTO escritorio.contrato (empresa_id, numero, pessoa_id, modelo, objeto, valor, periodicidade, dia_vencimento, inicio, fim, indice_reajuste, foro, texto, situacao,
                                                 prazo_meses, renovacao_automatica)
                VALUES (@e, (SELECT COALESCE(MAX(numero), 0) + 1 FROM escritorio.contrato WHERE empresa_id = @e), @p, @m, @obj, @v, @per, @dia, @i, @f, @ind, @foro, @txt, @sit,
                        @prazo, @renova)
                RETURNING numero
                """, ct, campos)
            : await _db.EscalarAsync<int?>("""
                UPDATE escritorio.contrato SET pessoa_id = @p, modelo = @m, objeto = @obj, valor = @v, periodicidade = @per, dia_vencimento = @dia, inicio = @i, fim = @f,
                       indice_reajuste = @ind, foro = @foro, texto = @txt, situacao = @sit, prazo_meses = @prazo, renovacao_automatica = @renova
                 WHERE id = @id AND empresa_id = @e RETURNING numero
                """, ct, campos) ?? throw new ViolacaoRegraException("Contrato não encontrado."));
    }

    public async Task<Resultado> ExcluirContratoAsync(long escritorio, long id, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado.Falha(negado);
        await _db.ExecutarAsync("DELETE FROM escritorio.contrato WHERE id = @id AND empresa_id = @e", ct, ("id", id), ("e", escritorio));
        return Resultado.Ok();
    }

    // ------------------------------------------------------------------ parcelas do contrato

    private async Task<ContratoEscritorio?> ContratoAsync(long escritorio, long contratoId, long usuarioId, CancellationToken ct)
        => (await ListarContratosAsync(escritorio, usuarioId, ct)).FirstOrDefault(c => c.Id == contratoId);

    /// <summary>Cobranças já lançadas pelo contrato (não canceladas), da primeira à última competência.</summary>
    public async Task<List<CobrancaHonorario>> ParcelasDoContratoAsync(long escritorio, long contratoId, long usuarioId, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT id, pessoa_id, competencia, valor, vencimento, situacao, parcela, parcelas
                  FROM escritorio.honorario_cobranca
                 WHERE empresa_id = @e AND contrato_id = @k AND situacao <> 'CANCELADA' ORDER BY competencia, id
                """, r => new CobrancaHonorario(r.GetInt64(0), r.GetInt64(1), r.GetFieldValue<DateOnly>(2), r.GetDecimal(3), r.GetFieldValue<DateOnly>(4),
                                                RegrasEscritorio.SituacaoCobrancaDe(r.GetString(5)), null, null, null, TipoCobranca.Honorario, null,
                                                r.IsDBNull(6) ? null : r.GetInt16(6), r.IsDBNull(7) ? null : r.GetInt16(7), null, contratoId),
                ct, ("e", escritorio), ("k", contratoId))
            : [];

    /// <summary>
    /// Gerar parcelas do contrato: lança as parcelas do prazo a partir do mês do início, ligadas ao contrato. Recusa se o contrato já tem
    /// parcelas (use Estender parcelas) ou se o cliente já tem honorário em alguma das competências.
    /// </summary>
    public async Task<Resultado<int>> GerarParcelasContratoAsync(long escritorio, long contratoId, bool vencimentoNoMesSeguinte, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        if (await ContratoAsync(escritorio, contratoId, usuarioId, ct) is not { } c) return Resultado<int>.Falha("Grave o contrato antes de gerar as parcelas.");
        if ((await ParcelasDoContratoAsync(escritorio, contratoId, usuarioId, ct)).Count > 0)
            return Resultado<int>.Falha("O contrato já tem parcelas lançadas: use Estender parcelas para lançar o prazo seguinte.");
        return await LancarCobrancasAsync(escritorio, RegrasEscritorio.ParcelasDoContrato(c, c.PrazoMeses, vencimentoNoMesSeguinte), usuarioId, ct);
    }

    /// <summary>
    /// Estender parcelas: lança mais um prazo do contrato, a partir da competência seguinte à da última parcela (mesmo vencimento), e
    /// estende o fim da vigência até o fim desse prazo.
    /// </summary>
    public async Task<Resultado<int>> EstenderParcelasContratoAsync(long escritorio, long contratoId, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        if (await ContratoAsync(escritorio, contratoId, usuarioId, ct) is not { } c) return Resultado<int>.Falha("Contrato não encontrado.");
        if ((await ParcelasDoContratoAsync(escritorio, contratoId, usuarioId, ct)).LastOrDefault() is not { } ultima)
            return Resultado<int>.Falha("O contrato ainda não tem parcelas: use Gerar parcelas do contrato.");
        var novas = RegrasEscritorio.ProximasParcelas(c, ultima);
        var r = await LancarCobrancasAsync(escritorio, novas, usuarioId, ct);
        if (!r.Sucesso) return r;
        var fim = RegrasEscritorio.Mes(novas[^1].Competencia).AddMonths(RegrasEscritorio.PassoMeses(c.Periodicidade)).AddDays(-1);
        await _db.ExecutarAsync("UPDATE escritorio.contrato SET fim = GREATEST(COALESCE(fim, @f), @f) WHERE id = @id AND empresa_id = @e",
                                ct, ("f", fim), ("id", contratoId), ("e", escritorio));
        return r;
    }

    /// <summary>
    /// Renovação automática: para cada contrato ativo com a renovação marcada cuja última parcela já venceu (até <paramref name="hoje"/>),
    /// lança as parcelas do prazo seguinte. Devolve quantos contratos foram renovados.
    /// </summary>
    public async Task<Resultado<int>> RenovarContratosAsync(long escritorio, DateOnly hoje, long usuarioId, CancellationToken ct = default)
    {
        if (await NegarAsync(usuarioId, escritorio, Permissao.EscritorioHonorarios, ct) is { } negado) return Resultado<int>.Falha(negado);
        var renovados = 0;
        foreach (var c in (await ListarContratosAsync(escritorio, usuarioId, ct)).Where(c => c.Ativo && c.RenovacaoAutomatica))
        {
            if ((await ParcelasDoContratoAsync(escritorio, c.Id, usuarioId, ct)).LastOrDefault() is not { } ultima || ultima.Vencimento > hoje) continue;
            if ((await EstenderParcelasContratoAsync(escritorio, c.Id, usuarioId, ct)).Sucesso) renovados++;
        }
        return Resultado<int>.Ok(renovados);
    }

    // ------------------------------------------------------------------ carteira

    /// <summary>Carteira: clientes ativos do cadastro próprio do escritório, com tarefas e honorários.</summary>
    public async Task<List<ClienteEscritorio>> CarteiraAsync(long escritorio, long usuarioId, DateOnly hoje, CancellationToken ct = default)
        => await PodeVerAsync(usuarioId, escritorio, ct)
            ? await _db.ListarAsync("""
                SELECT p.id, p.codigo, p.nome, p.documento, p.regime,
                       (SELECT COUNT(*)::int FROM escritorio.tarefa t WHERE t.pessoa_id = p.id AND t.situacao IN ('PENDENTE', 'ANDAMENTO')),
                       (SELECT COUNT(*)::int FROM escritorio.tarefa t WHERE t.pessoa_id = p.id AND t.situacao IN ('PENDENTE', 'ANDAMENTO') AND t.vencimento < @h),
                       COALESCE((SELECT c.valor FROM escritorio.honorario_contrato c WHERE c.pessoa_id = p.id AND (c.fim IS NULL OR c.fim >= @h)), 0),
                       COALESCE((SELECT SUM(c.valor) FROM escritorio.honorario_cobranca c WHERE c.pessoa_id = p.id AND c.situacao = 'ABERTA'), 0),
                       concat_ws(' · ', p.contato, p.telefone, p.email)
                  FROM escritorio.pessoa p
                 WHERE p.empresa_id = @e AND p.cliente AND p.ativo
                 ORDER BY p.nome
                """, r => new ClienteEscritorio(r.GetInt64(0), r.GetInt32(1), r.GetString(2), r.Texto(3), r.Texto(4), r.GetInt32(5), r.GetInt32(6), r.GetDecimal(7),
                                                r.GetDecimal(8), r.Texto(9)),
                ct, ("e", escritorio), ("h", hoje))
            : [];
}

internal static class AutorizadorEscritorio
{
    private static readonly Permissao[] Todas = [Permissao.EscritorioTarefas, Permissao.EscritorioHonorarios, Permissao.EscritorioRelatorios];

    public static async Task<bool> PodeVerEscritorioAsync(this Autorizador a, long usuarioId, long empresaId, CancellationToken ct)
    {
        var p = await a.ObterAsync(usuarioId, empresaId, ct);
        return p.Administrador || Todas.Any(p.Pode);
    }
}

/// <summary>Uma instância do serviço por conexão (<see cref="Vorticis.Infra.VorticisApp"/>).</summary>
public static class ServicosEscritorio
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Vorticis.Infra.VorticisApp, ServicoEscritorio> Instancias = new();

    public static ServicoEscritorio De(Vorticis.Infra.VorticisApp app) => Instancias.GetValue(app, a => new ServicoEscritorio(a.DataSource, a.Autorizador, a.Empresas));
}
