using Vorticis.Application.Relatorios;
using Vorticis.Infra.Importacao;
using Vorticis.Infra.Relatorios;

namespace Vorticis.Infra.Tests;

public class ExportadorExcelModeloTests
{
    [Fact]
    public void Gerar_tabela_sem_linhas_preserva_cabecalho_no_xlsx()
    {
        var colunas = new[] { "DATA", "DEBITO", "CREDITO", "VALOR", "HISTORICO" }
            .Select(c => new ColunaRelatorio(c)).ToList();

        var bytes = ExportadorExcel.Gerar([new TabelaRelatorio("Lançamentos", colunas, [])]);
        var arq = Path.Combine(Path.GetTempPath(), $"vorticis_modelo_{Guid.NewGuid():N}.xlsx");
        try
        {
            File.WriteAllBytes(arq, bytes);
            var lido = LeitorPlanilha.Ler(arq);
            Assert.True(lido.Sucesso);
            Assert.Equal(["DATA", "DEBITO", "CREDITO", "VALOR", "HISTORICO"], lido.Valor.Colunas);
            Assert.Empty(lido.Valor.Linhas);
        }
        finally
        {
            if (File.Exists(arq)) File.Delete(arq);
        }
    }
}
