using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorticis.Application.Sistema;

namespace Vorticis.Desktop.Comum.ViewModels;

public sealed record BackupLinha(ArquivoBackup Arquivo)
{
    public string Nome => Arquivo.Nome;
    public string Data => Arquivo.CriadoEm.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
    public string Tamanho => Arquivo.Bytes >= 1_048_576 ? $"{Arquivo.Bytes / 1_048_576.0:N1} MB" : $"{Arquivo.Bytes / 1024.0:N0} KB";
}

/// <summary>Configurações › Backup e restauração (somente administrador).</summary>
public partial class BackupViewModel(MainViewModelBase main) : ModuloViewModel(main)
{
    public ObservableCollection<BackupLinha> Arquivos { get; } = [];
    public ObservableCollection<PastaNuvemDetectada> PastasNuvemDetectadas { get; } = [];

    [ObservableProperty] private string _pasta = ServicoBackup.PastaPadrao;
    [ObservableProperty] private BackupLinha? _selecionado;
    [ObservableProperty] private bool _automaticoLigado = true;
    [ObservableProperty] private decimal? _automaticoManter = BackupAutomatico.ManterPadrao;
    [ObservableProperty] private string _ultimoAutomatico = "";
    [ObservableProperty] private string _resumoPasta = "";
    [ObservableProperty] private bool _nuvemLigado;
    [ObservableProperty] private string _pastaNuvem = "";
    [ObservableProperty] private decimal? _nuvemManter = BackupNuvem.ManterPadrao;
    [ObservableProperty] private string _resumoNuvem = "";
    [ObservableProperty] private PastaNuvemDetectada? _nuvemDetectadaSelecionada;

    partial void OnNuvemDetectadaSelecionadaChanged(PastaNuvemDetectada? value)
    {
        if (value is not null)
        {
            PastaNuvem = value.Caminho;
            NuvemLigado = true;
        }
    }

    private void MostrarAutomatico(BackupAutomatico b)
    {
        (AutomaticoLigado, AutomaticoManter) = (b.Ligado, b.Manter);
        UltimoAutomatico = b.Ultimo is { } u ? $"Último backup automático: {u.ToLocalTime():dd/MM/yyyy HH:mm}" : "Ainda não houve backup automático.";
    }

    private void MostrarNuvem(BackupNuvem n)
    {
        NuvemLigado = n.Ligado;
        PastaNuvem = n.Pasta ?? "";
        NuvemManter = n.Manter;
        ResumoNuvem = n.Ligado && !string.IsNullOrWhiteSpace(n.Pasta)
            ? $"Cópia na nuvem ativa: guarda os últimos {n.Manter} backups em {n.Pasta}."
            : "Cópia para pasta sincronizada (Google Drive / OneDrive) desligada.";
    }

    public bool TemPastasNuvemDetectadas => PastasNuvemDetectadas.Count > 0;

    [RelayCommand]
    private void DetectarNuvem()
    {
        Erros.Clear();
        Mensagem = null;
        PastasNuvemDetectadas.Clear();
        foreach (var p in ServicoBackup.DetectarPastasNuvem()) PastasNuvemDetectadas.Add(p);
        OnPropertyChanged(nameof(TemPastasNuvemDetectadas));
        if (PastasNuvemDetectadas.Count == 0)
            Mensagem = "Nenhuma pasta sincronizada do Google Drive ou OneDrive foi detectada automaticamente. Você pode escolher a pasta manualmente.";
        else
        {
            NuvemDetectadaSelecionada = PastasNuvemDetectadas[0];
            Mensagem = $"{PastasNuvemDetectadas.Count} pasta(s) sincronizada(s) encontrada(s). Escolha no seletor e clique em Gravar nuvem.";
        }
    }

    [RelayCommand]
    private void EspelharUltimoBackup()
    {
        Erros.Clear();
        Mensagem = null;
        if (!NuvemLigado || string.IsNullOrWhiteSpace(PastaNuvem))
        {
            Erros.Add("Ative a cópia na nuvem e informe a pasta sincronizada antes de espelhar.");
            return;
        }
        var ultimo = ServicoBackup.Listar(Pasta).FirstOrDefault();
        if (ultimo is null) { Erros.Add("Nenhum backup local encontrado para copiar."); return; }
        var r = ServicoBackup.EspelharParaNuvem(ultimo.Caminho, new BackupNuvem(true, PastaNuvem, (int)(NuvemManter ?? BackupNuvem.ManterPadrao)));
        MostrarResultado(r, r.Sucesso ? $"Backup {ultimo.Nome} copiado para {PastaNuvem.Trim()}." : "");
    }

    [RelayCommand]
    private async Task SalvarNuvemAsync()
    {
        Erros.Clear();
        Mensagem = null;
        if (main.App is not { } app || main.Sessao is not { } sessao) return;
        try
        {
            var manter = (int)(NuvemManter ?? BackupNuvem.ManterPadrao);
            var r = await app.ConfiguracoesGerais.SalvarBackupNuvemAsync(sessao, NuvemLigado, PastaNuvem, manter);
            MostrarResultado(r, NuvemLigado
                ? $"Cópia para nuvem ativada em {PastaNuvem.Trim()} (guarda os últimos {manter})."
                : "Cópia para pasta sincronizada na nuvem desligada.");
            if (r.Sucesso) MostrarNuvem(await app.ConfiguracoesGerais.BackupNuvemAsync());
        }
        catch (Exception ex) { Erros.Add($"Falha ao gravar configuração da nuvem: {ex.Message}"); }
    }

    [RelayCommand]
    private void AbrirPastaNuvem()
    {
        Erros.Clear();
        Mensagem = null;
        if (string.IsNullOrWhiteSpace(PastaNuvem)) { Erros.Add("Informe a pasta sincronizada do Google Drive ou OneDrive."); return; }
        try
        {
            var dir = PastaNuvem.Trim();
            Directory.CreateDirectory(dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true });
        }
        catch (Exception ex) { Erros.Add($"Não foi possível abrir a pasta da nuvem: {ex.Message}"); }
    }

    [RelayCommand]
    private async Task SalvarAutomaticoAsync()
    {
        Erros.Clear();
        Mensagem = null;
        if (main.App is not { } app || main.Sessao is not { } sessao) return;
        var r = await app.ConfiguracoesGerais.SalvarBackupAutomaticoAsync(sessao, AutomaticoLigado, (int)(AutomaticoManter ?? BackupAutomatico.ManterPadrao));
        MostrarResultado(r, AutomaticoLigado ? $"Backup automático ligado: guarda os últimos {AutomaticoManter:0}." : "Backup automático desligado.");
        if (r.Sucesso) MostrarAutomatico(await app.ConfiguracoesGerais.BackupAutomaticoAsync());
    }

    [RelayCommand]
    private void AtualizarLista() => Atualizar();

    [RelayCommand]
    private void AbrirPasta()
    {
        Erros.Clear();
        Mensagem = null;
        try
        {
            var dir = string.IsNullOrWhiteSpace(Pasta) ? ServicoBackup.PastaPadrao : Pasta.Trim();
            Directory.CreateDirectory(dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true });
        }
        catch (Exception ex) { Erros.Add($"Não foi possível abrir a pasta: {ex.Message}"); }
    }

    /// <summary>Ao abrir: a pasta escolhida (ou a padrão, no diretório de instalação).</summary>
    public async Task CarregarAsync()
    {
        var g = NovaGeracao();
        PastasNuvemDetectadas.Clear();
        foreach (var p in ServicoBackup.DetectarPastasNuvem()) PastasNuvemDetectadas.Add(p);
        if (main.App is { } app)
        {
            var pasta = await app.ConfiguracoesGerais.PastaBackupAsync();
            var automatico = await app.ConfiguracoesGerais.BackupAutomaticoAsync();
            var nuvem = await app.ConfiguracoesGerais.BackupNuvemAsync();
            if (!EhAtual(g)) return;                       // pasta escolhida enquanto carregava: não sobrescreve
            Pasta = pasta;
            MostrarAutomatico(automatico);
            MostrarNuvem(nuvem);
        }
        Atualizar();
    }

    /// <summary>Guarda a pasta atual como a pasta dos backups (usada também nos backups automáticos).</summary>
    [RelayCommand]
    private async Task SalvarPastaAsync()
    {
        Erros.Clear();
        Mensagem = null;
        if (main.App is not { } app || main.Sessao is not { } sessao) return;
        NovaGeracao();                                      // descarta uma leitura da pasta ainda em andamento
        var padrao = string.Equals(Pasta.Trim(), ServicoBackup.PastaPadrao, StringComparison.OrdinalIgnoreCase);
        var r = await app.ConfiguracoesGerais.SalvarPastaBackupAsync(sessao, padrao ? null : Pasta);
        MostrarResultado(r, padrao ? "Usando a pasta padrão (no diretório de instalação do programa)." : $"Os backups passam a ser gravados em {Pasta.Trim()}.");
        Atualizar();
    }

    [RelayCommand]
    private async Task UsarPastaPadraoAsync()
    {
        Pasta = ServicoBackup.PastaPadrao;
        await SalvarPastaAsync();
    }

    /// <summary>Exclui o arquivo de backup selecionado (pede confirmação).</summary>
    [RelayCommand]
    private async Task ExcluirAsync()
    {
        Erros.Clear();
        Mensagem = null;
        if (main.Sessao is not { } sessao) return;
        if (Selecionado is not { } sel) { Erros.Add("Selecione o backup a excluir."); return; }
        if (!await main.ConfirmarAsync("Excluir backup", $"Excluir definitivamente o arquivo de backup {sel.Nome} ({sel.Data})?", "Excluir", "Cancelar")) return;
        var r = ServicoBackup.Excluir(sessao, sel.Arquivo.Caminho);
        MostrarResultado(r, $"Backup {sel.Nome} excluído.");
        Atualizar();
    }

    public void Atualizar()
    {
        Arquivos.Clear();
        var lista = ServicoBackup.Listar(Pasta);
        foreach (var a in lista) Arquivos.Add(new BackupLinha(a));
        var totalBytes = lista.Sum(a => a.Bytes);
        var tam = totalBytes >= 1_048_576 ? $"{totalBytes / 1_048_576.0:N1} MB" : $"{totalBytes / 1024.0:N0} KB";
        ResumoPasta = lista.Count == 0 ? "Nenhum backup encontrado nesta pasta." : $"{lista.Count} {(lista.Count == 1 ? "backup" : "backups")} · {tam} ocupados";
    }

    [RelayCommand]
    private async Task GerarAsync()
    {
        Erros.Clear();
        Mensagem = null;
        if (main.App is not { } app || main.Sessao is not { } sessao) return;
        try
        {
            Ocupado = true;
            var nuvem = await app.ConfiguracoesGerais.BackupNuvemAsync();
            var r = await app.Backup.GerarAsync(sessao, Pasta, nuvem);
            var sufixoNuvem = r.Sucesso && nuvem.Ligado && !string.IsNullOrWhiteSpace(nuvem.Pasta)
                ? $" (copiado também para {nuvem.Pasta})" : "";
            MostrarResultado(r, r.Sucesso ? $"Backup gerado: {r.Valor}{sufixoNuvem}" : "");
            Atualizar();
        }
        finally
        {
            Ocupado = false;
        }
    }

    /// <summary>
    /// Substitui o banco pelo backup selecionado. Um alerta pede a senha de administrador (padrão VORTICIS);
    /// encerra a sessão ao final.
    /// </summary>
    [RelayCommand]
    private async Task RestaurarAsync()
    {
        Erros.Clear();
        Mensagem = null;
        if (main.App is not { } app || main.Sessao is not { } sessao) return;
        if (Selecionado is not { } sel) { Erros.Add("Selecione o backup a restaurar."); return; }
        var senha = await main.SolicitarSenhaAsync("Restaurar backup",
            $"ATENÇÃO: todo o conteúdo atual do banco será SUBSTITUÍDO pelo backup {sel.Nome} ({sel.Data}). " +
            "Antes, o sistema gera automaticamente uma cópia de segurança do estado atual. Ao final, todos os usuários precisam entrar novamente.\n\n" +
            "Para confirmar, informe a senha de administrador:", "Restaurar", "Cancelar");
        if (senha is null) return;
        if (!await app.ConfiguracoesGerais.VerificarSenhaAdministradorAsync(senha)) { Erros.Add("Senha de administrador incorreta. Nada foi restaurado."); return; }
        try
        {
            Ocupado = true;
            var origem = sel.Arquivo.Caminho;
            var r = await app.Backup.RestaurarAsync(sessao, origem, Pasta);
            if (!r.Sucesso) { MostrarResultado(r, ""); return; }
            // Reconecta (reaplica migrações, se o backup for de versão anterior) e volta ao login.
            await main.ReiniciarParaLoginAsync(
                $"Banco restaurado de {Path.GetFileName(origem)}. O estado anterior foi salvo em {Path.GetFileName(r.Valor)}. Entre novamente.");
        }
        finally
        {
            Ocupado = false;
        }
    }
}
