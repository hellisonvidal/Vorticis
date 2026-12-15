using Vorticis.Domain.Comum;
using Vorticis.Folha.Regras;

namespace Vorticis.Folha.Tests;

public class FatorRSimplesTests
{
    private static readonly TabelasLegais Tabelas2026 = new(
        new TabelaInss([new(1621m, 7.5m), new(2902.84m, 9m), new(4354.27m, 12m), new(8475.55m, 14m)]),
        new TabelaIrrf([new(2428.80m, 0m, 0m), new(2826.65m, 7.5m, 182.16m), new(3751.05m, 15m, 394.16m), new(4664.68m, 22.5m, 675.49m), new(null, 27.5m, 908.73m)], 189.59m, 607.20m, null),
        new TabelaSalarioFamilia(1980.38m, 67.54m),
        1621m,
        new ParametrosFgts(8m, 2m, 40m, 20m));

    private static readonly ParametrosProLabore ProLaborePadrao = new(11m, 20m);

    [Fact]
    public void AnexoIII_calcula_pro_labore_de_28_por_cento_sobre_faturamento_mensal_e_economia()
    {
        var entrada = new EntradaFatorR(
            FaturamentoMes: 20_000m,
            Rbt12: 0m,
            FolhaAtualMes: 0m,
            Folha11MesesAnteriores: 0m,
            Opcao: OpcaoAnexoSimplesServicos.AnexoIII_FatorR,
            AliquotaAnexoIII: 6m,
            AliquotaAnexoV: 15.5m);

        var r = CalculadoraFatorR.Calcular(entrada, Tabelas2026, ProLaborePadrao);

        Assert.True(r.Atingiu28Porcento);
        Assert.Equal(5_600m, r.FolhaMinimaMes);
        Assert.Equal(5_600m, r.ProLaboreSugeridoMes);
        Assert.Equal(28m, r.PercentualFatorR);
        Assert.Equal(1_200m, r.DasAnexoIII);
        Assert.Equal(3_100m, r.DasAnexoV);
        Assert.True(r.InssProLabore > 0);
        Assert.True(r.EconomiaAnexoIII > 0);
    }

    [Fact]
    public void AnexoIII_considera_rbt12_e_folha_dos_11_meses_anteriores()
    {
        var entrada = new EntradaFatorR(
            FaturamentoMes: 10_000m,
            Rbt12: 120_000m,
            FolhaAtualMes: 1_000m,
            Folha11MesesAnteriores: 30_000m,
            Opcao: OpcaoAnexoSimplesServicos.AnexoIII_FatorR);

        var r = CalculadoraFatorR.Calcular(entrada, Tabelas2026, ProLaborePadrao);

        // 28% de 120.000 = 33.600; já tem 30.000 (11m) + 1.000 (folha atual) = faltam 2.600 de pró-labore
        Assert.True(r.Atingiu28Porcento);
        Assert.Equal(3_600m, r.FolhaMinimaMes);
        Assert.Equal(2_600m, r.ProLaboreSugeridoMes);
        Assert.Equal(28m, r.PercentualFatorR);
    }

    [Fact]
    public void AnexoV_nao_sugere_pro_labore_obrigatorio()
    {
        var entrada = new EntradaFatorR(
            FaturamentoMes: 15_000m,
            Rbt12: 0m,
            FolhaAtualMes: 0m,
            Folha11MesesAnteriores: 0m,
            Opcao: OpcaoAnexoSimplesServicos.AnexoV);

        var r = CalculadoraFatorR.Calcular(entrada, Tabelas2026, ProLaborePadrao);

        Assert.Equal(0m, r.ProLaboreSugeridoMes);
        Assert.False(r.Atingiu28Porcento);
        Assert.Equal(2_325m, r.DasAnexoV);
    }
}
