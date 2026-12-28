using Vorticis.Domain.Comum;
using Vorticis.Domain.Seguranca;

namespace Vorticis.Application.Sistema;

public sealed record ArquivoBackup(string Caminho, DateTimeOffset CriadoEm, long Bytes)
{
    public string Nome => Path.GetFileName(Caminho);
}

/// <summary>Pasta sincronizada de nuvem detectada na máquina (Google Drive para Desktop ou OneDrive).</summary>
public sealed record PastaNuvemDetectada(string Provedor, string Caminho)
{
    public string Rotulo => $"{Provedor} ({Caminho})";
}

/// <summary>Cópia de segurança do banco inteiro (todas as empresas).</summary>
public interface IBackupBanco
{
    /// <summary>Gera um arquivo de backup em <paramref name="pasta"/> e devolve o caminho.</summary>
    Task<string> GerarAsync(string pasta, string prefixo, CancellationToken ct);

    /// <summary>Substitui o conteúdo do banco pelo do arquivo.</summary>
    Task RestaurarAsync(string arquivo, CancellationToken ct);
}

/// <summary>
/// Configurações › Backup e restauração (somente administrador). Antes de restaurar, gera automaticamente
/// um backup de segurança do estado atual, para que a restauração possa ser desfeita.
/// </summary>
public sealed class ServicoBackup(IBackupBanco backup)
{
    public const string Extensao = ".backup";

    /// <summary>
    /// Pasta padrão: "Backups" dentro do diretório de instalação do programa. Se ela não puder ser gravada
    /// (instalação em Arquivos de Programas para todos os usuários), usa Documentos\Vorticis Empresarial\Backups.
    /// </summary>
    public static string PastaPadrao => _pastaPadrao.Value;

    private static readonly Lazy<string> _pastaPadrao = new(() =>
    {
        var naInstalacao = Path.Combine(AppContext.BaseDirectory, "Backups");
        return PodeGravar(naInstalacao)
            ? naInstalacao
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Vorticis Empresarial", "Backups");
    });

    /// <summary>Verifica se é possível criar a pasta e gravar nela.</summary>
    public static bool PodeGravar(string pasta)
    {
        try
        {
            Directory.CreateDirectory(pasta);
            var teste = Path.Combine(pasta, $".vorticis_{Guid.NewGuid():N}.tmp");
            File.WriteAllBytes(teste, []);
            File.Delete(teste);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Exclui um arquivo de backup (somente administrador; só arquivos .backup).</summary>
    public static Resultado Excluir(SessaoUsuario sessao, string arquivo)
    {
        if (!sessao.Administrador) return Resultado.Falha("Somente administradores excluem backups.");
        if (!string.Equals(Path.GetExtension(arquivo), Extensao, StringComparison.OrdinalIgnoreCase))
            return Resultado.Falha("Só arquivos de backup do Vorticis (.backup) podem ser excluídos aqui.");
        if (!File.Exists(arquivo)) return Resultado.Falha($"Arquivo não encontrado: {arquivo}");
        try
        {
            File.Delete(arquivo);
            return Resultado.Ok();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Resultado.Falha($"Não foi possível excluir: {e.Message}");
        }
    }

    public static IReadOnlyList<ArquivoBackup> Listar(string pasta)
    {
        if (string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta)) return [];
        try
        {
            return new DirectoryInfo(pasta).GetFiles("*" + Extensao)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => new ArquivoBackup(f.FullName, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero), f.Length))
                .ToArray();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return [];
        }
    }

    public async Task<Resultado<string>> GerarAsync(SessaoUsuario sessao, string pasta, CancellationToken ct = default)
        => await GerarAsync(sessao, pasta, null, ct);

    public async Task<Resultado<string>> GerarAsync(SessaoUsuario sessao, string pasta, BackupNuvem? nuvem, CancellationToken ct = default)
    {
        if (!sessao.Administrador) return Resultado<string>.Falha("Somente administradores fazem backup.");
        try
        {
            Directory.CreateDirectory(pasta);
            var arquivo = await backup.GerarAsync(pasta, "vorticis", ct);
            if (nuvem is { Ligado: true })
            {
                var copia = EspelharParaNuvem(arquivo, nuvem);
                if (!copia.Sucesso)
                    return Resultado<string>.Falha($"Backup local gerado ({arquivo}), mas não foi possível copiar para a nuvem: {string.Join(" ", copia.Erros)}");
            }
            return Resultado<string>.Ok(arquivo);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Resultado<string>.Falha($"Falha no backup: {ex.Message}");
        }
    }

    public const string PrefixoAutomatico = "automatico";
    public const string SubpastaNuvemPadrao = "Backups Vorticis";

    /// <summary>
    /// Backup automático do dia: se estiver ligado e ainda não foi feito hoje (em nenhum computador), grava na pasta dos backups com o
    /// prefixo "automatico" e apaga os automáticos mais antigos que passarem do limite (os feitos à mão não são apagados).
    /// Se a cópia para pasta sincronizada (Google Drive / OneDrive) estiver ligada, espelha o arquivo gerado para lá.
    /// Roda para qualquer usuário que entrar: é o sistema que faz, com a configuração do administrador. Devolve o arquivo, ou null se não era a hora.
    /// </summary>
    public async Task<Resultado<string?>> AutomaticoDoDiaAsync(ServicoConfiguracoesGerais configuracoes, DateTimeOffset agora, CancellationToken ct = default)
    {
        try
        {
            var cfg = await configuracoes.BackupAutomaticoAsync(ct);
            if (!cfg.Ligado || cfg.Ultimo is { } u && u.ToLocalTime().Date >= agora.ToLocalTime().Date) return Resultado<string?>.Ok(null);
            await configuracoes.MarcarBackupAutomaticoAsync(agora, ct);
            var pasta = await configuracoes.PastaBackupAsync(ct);
            Directory.CreateDirectory(pasta);
            var arquivo = await backup.GerarAsync(pasta, PrefixoAutomatico, ct);
            Podar(pasta, cfg.Manter);
            var nuvem = await configuracoes.BackupNuvemAsync(ct);
            if (nuvem.Ligado)
            {
                var copia = EspelharParaNuvem(arquivo, nuvem);
                if (!copia.Sucesso)
                    return Resultado<string?>.Falha($"Backup automático local gerado ({arquivo}), mas falhou a cópia para a nuvem: {string.Join(" ", copia.Erros)}");
            }
            return Resultado<string?>.Ok(arquivo);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Resultado<string?>.Falha($"O backup automático do dia não foi feito: {ex.Message}");
        }
    }

    /// <summary>Apaga os backups automáticos mais antigos, deixando os <paramref name="manter"/> mais novos.</summary>
    public static int Podar(string pasta, int manter)
    {
        var velhos = Listar(pasta).Where(a => a.Nome.StartsWith(PrefixoAutomatico, StringComparison.OrdinalIgnoreCase)).Skip(Math.Max(1, manter)).ToList();
        foreach (var a in velhos)
        {
            try { File.Delete(a.Caminho); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* em uso: fica para a próxima */ }
        }
        return velhos.Count;
    }

    /// <summary>Apaga os backups mais antigos na pasta sincronizada da nuvem, deixando os <paramref name="manter"/> mais novos.</summary>
    public static int PodarNuvem(string pasta, int manter)
    {
        var velhos = Listar(pasta).Skip(Math.Max(1, manter)).ToList();
        foreach (var a in velhos)
        {
            try { File.Delete(a.Caminho); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* em uso: fica para a próxima */ }
        }
        return velhos.Count;
    }

    /// <summary>Copia um arquivo .backup gerado localmente para a pasta sincronizada (Google Drive / OneDrive) e aplica a retenção.</summary>
    public static Resultado<string?> EspelharParaNuvem(string arquivoOrigem, BackupNuvem nuvem)
    {
        if (!nuvem.Ligado || string.IsNullOrWhiteSpace(nuvem.Pasta)) return Resultado<string?>.Ok(null);
        if (!File.Exists(arquivoOrigem)) return Resultado<string?>.Falha($"Arquivo de origem não encontrado: {arquivoOrigem}");
        try
        {
            var pasta = nuvem.Pasta.Trim();
            Directory.CreateDirectory(pasta);
            var destino = Path.Combine(pasta, Path.GetFileName(arquivoOrigem));
            if (!string.Equals(Path.GetFullPath(arquivoOrigem), Path.GetFullPath(destino), StringComparison.OrdinalIgnoreCase))
                File.Copy(arquivoOrigem, destino, overwrite: true);
            PodarNuvem(pasta, nuvem.Manter);
            return Resultado<string?>.Ok(destino);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return Resultado<string?>.Falha(ex.Message);
        }
    }

    /// <summary>Detecta pastas sincronizadas locais do OneDrive e do Google Drive para Desktop.</summary>
    public static IReadOnlyList<PastaNuvemDetectada> DetectarPastasNuvem()
    {
        var lista = new List<PastaNuvemDetectada>();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Adicionar(string provedor, string? raiz)
        {
            if (string.IsNullOrWhiteSpace(raiz) || !Directory.Exists(raiz)) return;
            var destino = Path.Combine(raiz.Trim(), SubpastaNuvemPadrao);
            if (vistos.Add(Path.GetFullPath(destino))) lista.Add(new PastaNuvemDetectada(provedor, destino));
        }

        // OneDrive (variáveis de ambiente padrão do Windows e pasta do usuário)
        Adicionar("OneDrive Corporativo", Environment.GetEnvironmentVariable("OneDriveCommercial"));
        Adicionar("OneDrive", Environment.GetEnvironmentVariable("OneDriveConsumer"));
        Adicionar("OneDrive", Environment.GetEnvironmentVariable("OneDrive"));
        var perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(perfil))
        {
            Adicionar("OneDrive", Path.Combine(perfil, "OneDrive"));
            Adicionar("Google Drive", Path.Combine(perfil, "Google Drive"));
            Adicionar("Google Drive", Path.Combine(perfil, "Meu Drive"));
            Adicionar("Google Drive", Path.Combine(perfil, "My Drive"));
        }

        // Google Drive para Desktop (montado como unidade virtual, ex.: G:\Meu Drive)
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                if (!d.IsReady) continue;
                var raiz = d.RootDirectory.FullName;
                Adicionar("Google Drive", Path.Combine(raiz, "Meu Drive"));
                Adicionar("Google Drive", Path.Combine(raiz, "My Drive"));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* ignora unidades inacessíveis */ }

        return lista;
    }

    /// <returns>Caminho do backup de segurança gerado antes da restauração.</returns>
    public async Task<Resultado<string>> RestaurarAsync(SessaoUsuario sessao, string arquivo, string pastaSeguranca, CancellationToken ct = default)
    {
        if (!sessao.Administrador) return Resultado<string>.Falha("Somente administradores restauram backups.");
        if (!File.Exists(arquivo)) return Resultado<string>.Falha($"Arquivo não encontrado: {arquivo}");
        string seguranca;
        try
        {
            Directory.CreateDirectory(pastaSeguranca);
            seguranca = await backup.GerarAsync(pastaSeguranca, "antes_da_restauracao", ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Resultado<string>.Falha($"Restauração cancelada: não foi possível gerar o backup de segurança ({ex.Message}).");
        }
        try
        {
            await backup.RestaurarAsync(arquivo, ct);
            return Resultado<string>.Ok(seguranca);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Resultado<string>.Falha($"Falha na restauração: {ex.Message}. O estado anterior está salvo em {seguranca}.");
        }
    }
}
