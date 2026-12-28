using Vorticis.Folha.Cadastros;
using Vorticis.Folha.Esocial;

namespace Vorticis.Folha.Tests;

public class EsocialProLaboreTests
{
    [Fact]
    public void S1200_e_S1210_de_pro_labore_geram_xml_valido_com_categoria_722_e_dmDev_PROLABORE()
    {
        var emp = new EmpresaFolha(1, "11222333000181", "SERVICOS LTDA", "6201501", "SP", "3550308", null, null, null, null);
        var calc = new ProLaboreCalculo(1, 5, "Socio Teste", new(2026, 12, 1), 5600m, 616m, 300m, 4684m, 0m, "Fator R");
        var id = GeradoresEsocial.GerarId(emp.Cnpj, new DateTime(2026, 12, 15, 10, 0, 0), 1);

        var xml1200 = GeradoresEsocial.S1200ProLabore(id, emp, "12345678909", new(2026, 12, 1), calc);
        Assert.Contains("<ideDmDev>PROLABORE</ideDmDev>", xml1200);
        Assert.Contains("<codCateg>722</codCateg>", xml1200);
        Assert.Contains("<cpfTrab>12345678909</cpfTrab>", xml1200);
        Assert.Contains("<vrRubr>5600.00</vrRubr>", xml1200);
        Assert.Contains("<vrRubr>616.00</vrRubr>", xml1200);
        Assert.Empty(ValidadorXsdEsocial.ValidarEvento(xml1200, exigirAssinatura: false));

        var xml1210 = GeradoresEsocial.S1210ProLabore(id, emp, "12345678909", new(2026, 12, 1), calc, new(2027, 1, 5));
        Assert.Contains("<ideDmDev>PROLABORE</ideDmDev>", xml1210);
        Assert.Contains("<cpfBenef>12345678909</cpfBenef>", xml1210);
        Assert.Contains("<vrLiq>4684.00</vrLiq>", xml1210);
        Assert.Empty(ValidadorXsdEsocial.ValidarEvento(xml1210, exigirAssinatura: false));
    }
}
