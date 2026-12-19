using Vorticis.Domain.Comum;
using Vorticis.Domain.Contabil;

namespace Vorticis.Domain.Tests;

public class LayoutPersonalizadoImportacaoTests
{
    [Fact]
    public void CriarPersonalizado_por_lancamento_mapeia_cabecalhos_customizados_e_le_planilha()
    {
        var layout = LayoutImportacao.CriarPersonalizado(
        [
            ("DATA", "DT_LCTO"),
            ("DEBITO", "CTA_DEB"),
            ("CREDITO", "CTA_CRED"),
            ("VALOR", "VLR"),
            ("HISTORICO", "DESCRICAO"),
            ("DOCUMENTO", "DOC"),
        ]);

        Assert.Equal(ModeloLayout.UmaLinhaPorLancamento, layout.Modelo);
        Assert.True(layout.AceitaPartidaSimples);
        Assert.Equal("DT_LCTO", layout.ColunaData);
        Assert.Equal("CTA_DEB", layout.ColunaContaDebito);
        Assert.Equal("CTA_CRED", layout.ColunaContaCredito);
        Assert.Equal("VLR", layout.ColunaValor);

        var tabela = new TabelaImportada(
            ["DT_LCTO", "CTA_DEB", "CTA_CRED", "VLR", "DESCRICAO", "DOC"],
            [["10/03/2026", "1.1.01.001", "3.1.01.001", "1.500,00", "Receita de serviços", "NF 42"]]);

        var leitura = ImportadorLancamentos.Ler(tabela, layout);
        Assert.Empty(leitura.Erros);
        var lcto = Assert.Single(leitura.Lancamentos);
        Assert.Equal(new DateOnly(2026, 3, 10), lcto.Data);
        Assert.Equal(1500m, lcto.Total);
    }

    [Fact]
    public void CriarPersonalizado_por_partida_detecta_modo_quando_usa_conta_e_dc()
    {
        var layout = LayoutImportacao.CriarPersonalizado(
        [
            ("LANCAMENTO", "LOTE"),
            ("DATA", "DATA"),
            ("CONTA", "CONTA"),
            ("DC", "NATUREZA"),
            ("VALOR", "VALOR"),
        ]);

        Assert.Equal(ModeloLayout.UmaLinhaPorPartida, layout.Modelo);
        Assert.Equal("LOTE", layout.ColunaAgrupador);
        Assert.Equal("CONTA", layout.ColunaConta);
        Assert.Equal("NATUREZA", layout.ColunaDC);
    }
}
