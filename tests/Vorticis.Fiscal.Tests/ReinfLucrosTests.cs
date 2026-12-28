using System.Xml.Linq;
using Vorticis.Fiscal.Reinf;

namespace Vorticis.Fiscal.Tests;

public sealed class ReinfLucrosTests
{
    [Fact]
    public void RatearPorParticipacao_DivideProporcionalmenteEAjustaCentavosNoMaiorSocio()
    {
        var socios = new[]
        {
            new SocioLucro(1, "Ana", 'F', "11122233344", 50m),
            new SocioLucro(2, "Bruno", 'F', "22233344455", 30m),
            new SocioLucro(3, "Carla", 'F', "33344455566", 20m),
        };

        var rateio = RegrasReinfLucros.RatearPorParticipacao(100.01m, socios);

        Assert.Equal(3, rateio.Count);
        Assert.Equal(100.01m, rateio.Sum(x => x.Valor));
        Assert.Equal(50.01m, rateio.Single(x => x.Socio.Id == 1).Valor);
        Assert.Equal(30.00m, rateio.Single(x => x.Socio.Id == 2).Valor);
        Assert.Equal(20.00m, rateio.Single(x => x.Socio.Id == 3).Valor);
    }

    [Fact]
    public void RatearPorParticipacao_SemPercentuaisDivideEmPartesIguais()
    {
        var socios = new[]
        {
            new SocioLucro(1, "Ana", 'F', "11122233344", null),
            new SocioLucro(2, "Bruno", 'F', "22233344455", null),
            new SocioLucro(3, "Carla", 'F', "33344455566", null),
        };

        var rateio = RegrasReinfLucros.RatearPorParticipacao(100m, socios);

        Assert.Equal(3, rateio.Count);
        Assert.Equal(100.00m, rateio.Sum(x => x.Valor));
        Assert.Equal(33.34m, rateio[0].Valor);
        Assert.Equal(33.33m, rateio[1].Valor);
        Assert.Equal(33.33m, rateio[2].Valor);
    }

    [Fact]
    public void RatearPorParticipacao_ValorZeroOuSemSociosRetornaVazio()
    {
        var socios = new[] { new SocioLucro(1, "Ana", 'F', "11122233344", 100m) };
        Assert.Empty(RegrasReinfLucros.RatearPorParticipacao(0m, socios));
        Assert.Empty(RegrasReinfLucros.RatearPorParticipacao(1000m, []));
    }

    [Fact]
    public void ConsolidarInforme_AgrupaESomaPagamentosPorSocio()
    {
        var dists = new[]
        {
            new DistribuicaoLucro(1, 10, "Bruno", 'F', "22233344455", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15), 5000m),
            new DistribuicaoLucro(2, 11, "Ana", 'F', "11122233344", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15), 8000m),
            new DistribuicaoLucro(3, 10, "Bruno", 'F', "22233344455", new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 15), 3500.50m),
        };

        var informe = RegrasReinfLucros.ConsolidarInforme(dists);

        Assert.Equal(2, informe.Count);
        Assert.Equal("Ana", informe[0].Nome);
        Assert.Equal(1, informe[0].Pagamentos);
        Assert.Equal(8000m, informe[0].TotalAnual);
        Assert.Equal("Bruno", informe[1].Nome);
        Assert.Equal(2, informe[1].Pagamentos);
        Assert.Equal(8500.50m, informe[1].TotalAnual);
    }

    [Fact]
    public void GerarId_SeguePadraoReinf36Caracteres()
    {
        var id = GeradoresReinf.GerarId("12.345.678/0001-99", new DateTime(2026, 3, 20, 14, 5, 9), 7);
        Assert.Equal("ID1123456780000002026032014050900007", id);
        Assert.Equal(36, id.Length);
    }

    [Fact]
    public void R4010_GeraXmlValidoNatureza12001ParaSocioPf()
    {
        var socio = new SocioLucro(1, "Maria Silva", 'F', "123.456.789-01", 60m);
        var pgtos = new[]
        {
            new DistribuicaoLucro(1, 1, "Maria Silva", 'F', "123.456.789-01", new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 20), 15000.50m),
            new DistribuicaoLucro(2, 1, "Maria Silva", 'F', "123.456.789-01", new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 10), 5000m),
        };

        var xml = GeradoresReinf.R4010("ID1123456780000002026032014050900001", "12.345.678/0001-99", new DateOnly(2026, 3, 1), socio, pgtos, ambiente: 1);
        var doc = XDocument.Parse(xml);
        XNamespace ns = "http://www.reinf.esocial.gov.br/schemas/evt4010PagtoBeneficiarioPF/v2_01_02";

        Assert.Equal("Reinf", doc.Root!.Name.LocalName);
        Assert.Equal(ns, doc.Root.Name.Namespace);
        Assert.Equal("2026-03", doc.Descendants(ns + "perApur").Single().Value);
        Assert.Equal("1", doc.Descendants(ns + "tpAmb").Single().Value);
        Assert.Equal("12345678", doc.Descendants(ns + "nrInsc").Single().Value);
        Assert.Equal("12345678000199", doc.Descendants(ns + "nrInscEstab").Single().Value);
        Assert.Equal("12345678901", doc.Descendants(ns + "cpfBenef").Single().Value);
        Assert.Equal("12001", doc.Descendants(ns + "natRend").Single().Value);

        var infos = doc.Descendants(ns + "infoPgto").ToList();
        Assert.Equal(2, infos.Count);
        Assert.Equal("2026-03-10", infos[0].Element(ns + "dtFG")!.Value);
        Assert.Equal("5000,00", infos[0].Element(ns + "vlrRendBruto")!.Value);
        Assert.Equal("0,00", infos[0].Element(ns + "vlrIR")!.Value);
        Assert.Equal("2026-03-20", infos[1].Element(ns + "dtFG")!.Value);
        Assert.Equal("15000,50", infos[1].Element(ns + "vlrRendBruto")!.Value);
    }

    [Fact]
    public void R4020_GeraXmlValidoNatureza12001ParaSocioPj()
    {
        var socio = new SocioLucro(2, "Holding Participações Ltda", 'J', "98.765.432/0001-10", 40m);
        var pgtos = new[]
        {
            new DistribuicaoLucro(3, 2, socio.Nome, 'J', socio.CpfCnpj, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 25), 25000m),
        };

        var xml = GeradoresReinf.R4020("ID1123456780000002026032014050900002", "12.345.678/0001-99", new DateOnly(2026, 3, 1), socio, pgtos);
        var doc = XDocument.Parse(xml);
        XNamespace ns = "http://www.reinf.esocial.gov.br/schemas/evt4020PagtoBeneficiarioPJ/v2_01_02";

        Assert.Equal(ns, doc.Root!.Name.Namespace);
        Assert.Equal("98765432000110", doc.Descendants(ns + "cnpjBenef").Single().Value);
        Assert.Equal("12001", doc.Descendants(ns + "natRend").Single().Value);
        Assert.Equal("25000,00", doc.Descendants(ns + "vlrBruto").Single().Value);
    }

    [Fact]
    public void R4099_GeraFechamentoEReabertura()
    {
        var xmlFechar = GeradoresReinf.R4099("ID1123456780000002026032014050900003", "12.345.678/0001-99", new DateOnly(2026, 3, 1), fechar: true);
        var xmlReabrir = GeradoresReinf.R4099("ID1123456780000002026032014050900004", "12.345.678/0001-99", new DateOnly(2026, 3, 1), fechar: false);
        XNamespace ns = "http://www.reinf.esocial.gov.br/schemas/evt4099FechamentoDirf/v2_01_02";

        Assert.Equal("0", XDocument.Parse(xmlFechar).Descendants(ns + "fechRet").Single().Value);
        Assert.Equal("1", XDocument.Parse(xmlReabrir).Descendants(ns + "fechRet").Single().Value);
    }
}
