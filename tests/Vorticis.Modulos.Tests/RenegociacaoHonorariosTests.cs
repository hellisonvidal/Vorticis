using Vorticis.Escritorio;

namespace Vorticis.Modulos.Tests;

public class RenegociacaoHonorariosTests
{
    [Fact]
    public void RenegociarParcelas_soma_originais_aplica_juros_multa_desconto_e_divide_em_parcelas()
    {
        var originais = new[]
        {
            new CobrancaHonorario(1, 10, new(2026, 10, 1), 500m, new(2026, 10, 10), SituacaoCobranca.Aberta, null, null, "Empresa Teste"),
            new CobrancaHonorario(2, 10, new(2026, 11, 1), 500m, new(2026, 11, 10), SituacaoCobranca.Aberta, null, null, "Empresa Teste"),
        };

        // 1000 + 80 juros + 20 multa - 50 desconto = 1050 em 3x de 350
        var novas = RegrasEscritorio.RenegociarParcelas(originais, juros: 80m, multa: 20m, desconto: 50m,
            quantidadeParcelas: 3, primeiroVencimento: new(2027, 1, 15), intervaloDias: 0, descricao: "Acordo 2027");

        Assert.Equal(3, novas.Count);
        Assert.Equal(1050m, novas.Sum(x => x.Valor));
        Assert.All(novas, p =>
        {
            Assert.Equal(10, p.PessoaId);
            Assert.Equal(TipoCobranca.Avulsa, p.Tipo);
            Assert.Equal(SituacaoCobranca.Aberta, p.Situacao);
            Assert.Equal("Acordo 2027", p.Descricao);
            Assert.Equal(3, p.Parcelas);
        });
        Assert.Equal(new DateOnly(2027, 1, 15), novas[0].Vencimento);
        Assert.Equal(new DateOnly(2027, 2, 15), novas[1].Vencimento);
        Assert.Equal(new DateOnly(2027, 3, 15), novas[2].Vencimento);
    }

    [Fact]
    public void RenegociarParcelas_coloca_diferenca_de_centavos_na_primeira_parcela_e_respeita_intervalo_dias()
    {
        var originais = new[]
        {
            new CobrancaHonorario(1, 10, new(2026, 10, 1), 100m, new(2026, 10, 10), SituacaoCobranca.Aberta, null, null, "Empresa Teste"),
        };

        var novas = RegrasEscritorio.RenegociarParcelas(originais, 0m, 0m, 0m,
            quantidadeParcelas: 3, primeiroVencimento: new(2027, 1, 10), intervaloDias: 15);

        Assert.Equal(3, novas.Count);
        Assert.Equal(33.34m, novas[0].Valor);
        Assert.Equal(33.33m, novas[1].Valor);
        Assert.Equal(33.33m, novas[2].Valor);
        Assert.Equal(100m, novas.Sum(x => x.Valor));
        Assert.Equal(new DateOnly(2027, 1, 10), novas[0].Vencimento);
        Assert.Equal(new DateOnly(2027, 1, 25), novas[1].Vencimento);
        Assert.Equal(new DateOnly(2027, 2, 9), novas[2].Vencimento);
    }
}
