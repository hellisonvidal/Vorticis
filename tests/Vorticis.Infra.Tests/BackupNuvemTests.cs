using Vorticis.Application.Sistema;

namespace Vorticis.Infra.Tests;

public class BackupNuvemTests
{
    [Fact]
    public void EspelharParaNuvem_copia_arquivo_e_aplica_retencao()
    {
        var raiz = Path.Combine(Path.GetTempPath(), $"vorticis_nuvem_{Guid.NewGuid():N}");
        var origemDir = Path.Combine(raiz, "local");
        var nuvemDir = Path.Combine(raiz, "onedrive");
        Directory.CreateDirectory(origemDir);
        try
        {
            var cfg = new BackupNuvem(Ligado: true, Pasta: nuvemDir, Manter: 2);
            for (var i = 1; i <= 3; i++)
            {
                var arq = Path.Combine(origemDir, $"vorticis_0{i}.backup");
                File.WriteAllText(arq, $"conteudo {i}");
                File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddMinutes(i));
                var r = ServicoBackup.EspelharParaNuvem(arq, cfg);
                Assert.True(r.Sucesso);
                Assert.NotNull(r.Valor);
                Assert.True(File.Exists(r.Valor));
            }

            var restantes = ServicoBackup.Listar(nuvemDir);
            Assert.Equal(2, restantes.Count);
        }
        finally
        {
            if (Directory.Exists(raiz)) Directory.Delete(raiz, true);
        }
    }

    [Fact]
    public void EspelharParaNuvem_desligado_nao_copia()
    {
        var r = ServicoBackup.EspelharParaNuvem("/caminho/inexistente.backup", new BackupNuvem(Ligado: false, Pasta: null));
        Assert.True(r.Sucesso);
        Assert.Null(r.Valor);
    }
}
