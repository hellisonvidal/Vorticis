using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Vorticis.Domain.Seguranca;
using Vorticis.Erp;
using Vorticis.Fiscal;
using Vorticis.Fiscal.Integracao;

namespace Vorticis.Erp.Desktop.ViewModels;

/// <summary>
/// Integrações › Exportar para a contabilidade: gera um pacote .zip com participantes, produtos, notas fiscais (entrada e saída),
/// duplicatas/baixas financeiras e, opcionalmente, a posição de estoque do fechamento, para importar em um clique na Vorticis Suite.
/// </summary>
public partial class ExportacaoContabilidadeViewModel(IContexto contexto) : ModuloViewModel(contexto)
{
    [ObservableProperty] private DateTime? _inicio = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime? _fim = DateTime.Today;
    [ObservableProperty] private bool _incluirEstoque = true;
    [ObservableProperty] private string _resumo = "";

    public bool PodeExportar => Contexto.Pode(Permissao.FiscalDocumentosConsultar) || Contexto.Pode(Permissao.ErpRelatorios)
                                || Contexto.Pode(Permissao.ErpVendas) || Contexto.Pode(Permissao.ErpCompras);

    public void AtualizarPermissoes() => OnPropertyChanged(nameof(PodeExportar));

    [RelayCommand]
    private Task ExportarAsync() => ExecutarAsync(async (app, empresa, usuario) =>
    {
        var ini = DateOnly.FromDateTime(Inicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        var fim = DateOnly.FromDateTime(Fim ?? DateTime.Today);
        if (fim < ini) { Erros.Add("A data final não pode ser anterior à data inicial."); return; }

        IReadOnlyList<ItemEstoquePacote>? estoque = null;
        if (IncluirEstoque)
        {
            var pos = await app.Erp().ProdutosAsync(empresa, usuario);
            estoque = pos.Where(p => p.Saldo > 0)
                         .Select(p => new ItemEstoquePacote(p.Codigo, p.Descricao, p.Unidade, p.Saldo, p.CustoMedio))
                         .ToList();
        }

        var r = await app.Fiscal().IntegracaoGerencial.ExportarAsync(empresa, ini, fim, usuario,
            dataEstoque: IncluirEstoque ? fim : null, estoque: estoque);
        if (!r.Sucesso) { MostrarResultado(r, ""); return; }

        var p = r.Valor.Pacote;
        var baixas = p.Documentos.Sum(d => d.Parcelas.Sum(x => x.Baixas.Count));
        var caminho = ArquivosGerados.Salvar(r.Valor.NomeArquivo, r.Valor.ConteudoZip);
        Resumo = $"Período {ini:dd/MM/yyyy} a {fim:dd/MM/yyyy} · {p.Participantes.Count} participante(s) · {p.Produtos.Count} produto(s) · "
                 + $"{p.Documentos.Count} nota(s) fiscal(is) · {baixas} baixa(s) financeira(s)"
                 + (p.Estoque is { Count: > 0 } e ? $" · {e.Count} item(ns) de estoque" : "") + ".";
        Mensagem = $"Pacote gerado para a contabilidade: {caminho}";
    });
}
