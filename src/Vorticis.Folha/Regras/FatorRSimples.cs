using Vorticis.Domain.Comum;

namespace Vorticis.Folha.Regras;

/// <summary>Opção de tributação para empresas de serviços do Simples Nacional sujeitas ao Fator R (LC 123/2006, art. 18, § 5º-J).</summary>
public enum OpcaoAnexoSimplesServicos
{
    /// <summary>Anexo III: exige folha de pagamento (incluindo pró-labore) igual ou superior a 28% do faturamento.</summary>
    AnexoIII_FatorR,
    /// <summary>Anexo V: sem exigência de 28% de folha sobre o faturamento.</summary>
    AnexoV,
}

public sealed record EntradaFatorR(
    decimal FaturamentoMes,
    decimal Rbt12,
    decimal FolhaAtualMes,
    decimal Folha11MesesAnteriores,
    OpcaoAnexoSimplesServicos Opcao,
    decimal AliquotaAnexoIII = 6m,
    decimal AliquotaAnexoV = 15.5m,
    decimal InssOutrasFontes = 0m,
    int DependentesIrrf = 0);

public sealed record ResultadoFatorR(
    OpcaoAnexoSimplesServicos Opcao,
    decimal PercentualFatorR,
    decimal FolhaMinimaMes,
    decimal ProLaboreSugeridoMes,
    decimal DasAnexoIII,
    decimal DasAnexoV,
    decimal InssProLabore,
    decimal IrrfProLabore,
    decimal CustoTotalAnexoIII,
    decimal CustoTotalAnexoV,
    decimal EconomiaAnexoIII,
    bool Atingiu28Porcento,
    string Resumo);

/// <summary>
/// Calcula o Fator R (28% da folha sobre o faturamento) para empresas de serviços do Simples Nacional,
/// determinando o pró-labore necessário para enquadramento no Anexo III e comparando o custo total com o Anexo V.
/// </summary>
public static class CalculadoraFatorR
{
    public const decimal LimiteFatorR = 0.28m;

    public static ResultadoFatorR Calcular(EntradaFatorR e, TabelasLegais tabelas, ParametrosProLabore parametrosProLabore)
    {
        var fatMes = Math.Max(0m, e.FaturamentoMes);
        var rbt12 = Math.Max(0m, e.Rbt12);
        var folhaAtual = Math.Max(0m, e.FolhaAtualMes);
        var folha11m = Math.Max(0m, e.Folha11MesesAnteriores);

        // Folha mínima no mês para atingir 28% (considerando RBT12 quando informada, ou 28% direto do faturamento do mês)
        decimal folhaMinimaMes;
        decimal basePercentual;
        if (rbt12 > 0)
        {
            var folhaNecessaria12m = Math.Ceiling(rbt12 * LimiteFatorR * 100m) / 100m;
            folhaMinimaMes = Math.Max(0m, folhaNecessaria12m - folha11m);
            basePercentual = rbt12;
        }
        else
        {
            folhaMinimaMes = Math.Ceiling(fatMes * LimiteFatorR * 100m) / 100m;
            basePercentual = fatMes;
        }

        var proLaboreNecessario = Math.Max(0m, folhaMinimaMes - folhaAtual);
        var proLaboreAplicado = e.Opcao == OpcaoAnexoSimplesServicos.AnexoIII_FatorR ? proLaboreNecessario : 0m;

        // Encargos sobre o pró-labore necessário para o Anexo III (CPP está no DAS nos Anexos III e V)
        var encargos = CalculoProLabore.Calcular(proLaboreNecessario, e.InssOutrasFontes, e.DependentesIrrf, tabelas, parametrosProLabore, RegimeEncargos.SimplesSemCpp);

        var dasIII = Dinheiro.Arredondar(fatMes * Math.Max(0m, e.AliquotaAnexoIII) / 100m);
        var dasV = Dinheiro.Arredondar(fatMes * Math.Max(0m, e.AliquotaAnexoV) / 100m);
        var custoIII = dasIII + encargos.Inss + encargos.Irrf;
        var custoV = dasV;
        var economia = custoV - custoIII;

        var folhaConsiderada = rbt12 > 0
            ? folha11m + folhaAtual + proLaboreAplicado
            : folhaAtual + proLaboreAplicado;
        var percentual = basePercentual > 0 ? Math.Round(folhaConsiderada / basePercentual * 100m, 2) : 0m;
        var atingiu = basePercentual > 0 && folhaConsiderada / basePercentual >= LimiteFatorR;

        var resumo = e.Opcao == OpcaoAnexoSimplesServicos.AnexoIII_FatorR
            ? $"Anexo III (Fator R {Formato.Num(percentual)}%): pró-labore sugerido {Formato.Moeda(proLaboreAplicado)} " +
              $"(INSS {Formato.Moeda(encargos.Inss)}, IRRF {Formato.Moeda(encargos.Irrf)}) · " +
              $"DAS III {Formato.Moeda(dasIII)} (total {Formato.Moeda(custoIII)}) × DAS V {Formato.Moeda(dasV)} · " +
              (economia >= 0 ? $"economia estimada de {Formato.Moeda(economia)} no Anexo III." : $"Anexo V fica {Formato.Moeda(-economia)} mais barato.")
            : $"Anexo V selecionado (sem exigência de 28%): DAS V estimado {Formato.Moeda(dasV)} × " +
              $"custo no Anexo III com pró-labore de {Formato.Moeda(proLaboreNecessario)} seria {Formato.Moeda(custoIII)}.";

        return new ResultadoFatorR(e.Opcao, percentual, folhaMinimaMes, proLaboreAplicado, dasIII, dasV,
            encargos.Inss, encargos.Irrf, custoIII, custoV, economia, atingiu, resumo);
    }
}
