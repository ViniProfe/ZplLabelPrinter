using System;
using System.Threading;
using System.Threading.Tasks;
using ZplLabelPrinter.Models;

namespace ZplLabelPrinter.Services
{
    public static class PrinterService
    {
        public static async Task EnviarAsync(PrinterSettings cfg, string zpl, CancellationToken ct = default)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));

            if (cfg.Modo == ModoEnvio.Tcp)
            {
                await TcpPrinterService.EnviarAsync(cfg.Ip, cfg.Porta, zpl, cfg.TimeoutMs, ct).ConfigureAwait(false);
                LogService.Info($"Enviado via TCP → {cfg.Ip}:{cfg.Porta}");
            }
            else
            {
                await Task.Run(() => RawPrinterHelper.EnviarString(cfg.NomeSpooler, zpl), ct).ConfigureAwait(false);
                LogService.Info($"Enviado via Spooler → '{cfg.NomeSpooler}'");
            }
        }
    }
}