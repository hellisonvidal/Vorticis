using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorticis.Domain.Seguranca;
using Vorticis.Fiscal;
using Vorticis.Fiscal.Integracao;

namespace Vorticis.Fiscal.Desktop.ViewModels;

/// <summary>
/// Integrações › Importar do Vorticis Gerencial: lê o pacote .zip gerado pelo Vorticis Gerencial, valida o CNPJ da empresa ativa,
/// mostra a prévia e importa participantes, produtos, notas fiscais, duplicatas/baixas e inventário sem duplicar registros.
/// </summary>
public partial class ImportacaoGerencialViewModel(IContexto contexto) : ModuloViewModel(contexto)
{
    private PacoteGerencial? _pacote;

    public ObservableCollection<string> Avisos { get; } = [];

    [ObservableProperty] private string _arquivo = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(PodeImportar))] private string _previa = "";
    [ObservableProperty] private bool _importarBaixas = true;
    [ObservableProperty] private bool _importarEstoque = true;
    [ObservableProperty] private string _contaPadraoBaixa = "";
    [ObservableProperty] private string _contaEstoque = "";
    [ObservableProperty] private string _resultado = "";

    public bool PodeManter => Contexto.Pode(Permissao.FiscalDocumentosImportar);
    public bool PodeImportar => PodeManter && _pacote is not null;

    public void AtualizarPermissoes()
    {
        OnPropertyChanged(nameof(PodeManter));
        OnPropertyChanged(nameof(PodeImportar));
    }

    public void Limpar()
    {
        _pacote = null;
        (Arquivo, Previa, Resultado) = ("", "", "");
        Avisos.Clear();
        Erros.Clear();
        Mensagem = null;
        OnPropertyChanged(nameof(PodeImportar));
    }

    /// <summary>Carrega o arquivo .zip escolhido e monta a prévia do conteúdo.</summary>
    public async Task CarregarArquivoAsync(string caminho)
    {
        Erros.Clear();
        Mensagem = null;
        Resultado = "";
        Avisos.Clear();
        _pacote = null;
        Arquivo = caminho;
        if (string.IsNullOrWhiteSpace(caminho) || !File.Exists(caminho))
        {
            Previa = "";
            OnPropertyChanged(nameof(PodeImportar));
            return;
        }
        try
        {
            var bytes = await File.ReadAllBytesAsync(caminho);
            var r = ServicoIntegracaoGerencial.LerPacote(bytes);
            if (!r.Sucesso) { MostrarResultado(r, ""); Previa = ""; OnPropertyChanged(nameof(PodeImportar)); return; }
            _pacote = r.Valor;
            var p = r.Valor;
            var baixas = p.Documentos.Sum(d => d.Parcelas.Sum(x => x.Baixas.Count));
            Previa = $"Empresa: {p.EmpresaRazaoSocial} (CNPJ {p.EmpresaCnpj})\n"
                     + $"Período: {p.Inicio:dd/MM/yyyy} a {p.Fim:dd/MM/yyyy} (gerado em {p.GeradoEm.LocalDateTime:dd/MM/yyyy HH:mm})\n"
                     + $"Conteúdo: {p.Participantes.Count} participante(s) · {p.Produtos.Count} produto(s) · {p.Documentos.Count} nota(s) fiscal(is) · "
                     + $"{baixas} baixa(s) financeira(s)"
                     + (p.Estoque is { Count: > 0 } e ? $" · {e.Count} item(ns) de estoque ({p.DataEstoque:dd/MM/yyyy})" : "");
            OnPropertyChanged(nameof(PodeImportar));
        }
        catch (Exception ex)
        {
            Erros.Add($"Não foi possível ler o arquivo: {ex.Message}");
            Previa = "";
            OnPropertyChanged(nameof(PodeImportar));
        }
    }

    [RelayCommand]
    private Task ImportarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        if (_pacote is null) { Erros.Add("Escolha primeiro o pacote .zip gerado pelo Vorticis Gerencial."); return; }
        Avisos.Clear();
        Resultado = "";
        var r = await app.Fiscal().IntegracaoGerencial.ImportarAsync(
            empresa, _pacote, usuario,
            importarBaixas: ImportarBaixas,
            importarEstoque: ImportarEstoque,
            contaPadraoBaixa: string.IsNullOrWhiteSpace(ContaPadraoBaixa) ? null : ContaPadraoBaixa.Trim(),
            contaEstoque: string.IsNullOrWhiteSpace(ContaEstoque) ? null : ContaEstoque.Trim());
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }

        var res = r.Valor;
        foreach (var a in res.Avisos) Avisos.Add(a);
        Resultado = $"Importação concluída: {res.ParticipantesCriados} participante(s) novo(s) · {res.ProdutosCriados} produto(s) novo(s) · "
                    + $"{res.NotasImportadas} nota(s) importada(s) ({res.NotasJaExistentes} já existente(s)) · {res.BaixasRegistradas} baixa(s) registrada(s)"
                    + (res.InventarioImportado ? " · inventário (bloco H) gravado." : ".");
        Mensagem = res.Avisos.Count == 0
            ? "Pacote do Vorticis Gerencial importado com sucesso."
            : $"Pacote importado com {res.Avisos.Count} aviso(s): confira a lista abaixo.";
    }, Permissao.FiscalDocumentosImportar);
}
