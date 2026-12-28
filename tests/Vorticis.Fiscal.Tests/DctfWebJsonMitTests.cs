using System.Text.Json;
using Vorticis.Fiscal.Dctf;

namespace Vorticis.Fiscal.Tests;

public class DctfWebJsonMitTests
{
    [Fact]
    public void GerarJsonMit_serializa_periodo_cnpj_debitos_e_total()
    {
        var decl = new DeclaracaoDctf(
            new(2026, 11, 1),
            [
                new("IRPJ", "2089", "IRPJ Presumido", 1500m),
                new("CSLL", "2372", "CSLL Presumido", 600m),
            ],
            []);

        var json = ServicoDctfWeb.GerarJsonMit(decl, "11.222.333/0001-81");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal(11, root.GetProperty("PeriodoApuracao").GetProperty("MesApuracao").GetInt32());
        Assert.Equal(2026, root.GetProperty("PeriodoApuracao").GetProperty("AnoApuracao").GetInt32());
        Assert.Equal("11222333000181", root.GetProperty("DadosIniciais").GetProperty("Cnpj").GetString());
        Assert.False(root.GetProperty("DadosIniciais").GetProperty("SemMovimento").GetBoolean());
        Assert.Equal(2, root.GetProperty("Debitos").GetArrayLength());
        Assert.Equal(2100m, root.GetProperty("TotalMit").GetDecimal());
    }
}
