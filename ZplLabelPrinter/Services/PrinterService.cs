using System;
using System.Diagnostics;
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
                var stopwatch = Stopwatch.StartNew();
                try
                {
                    // Tenta enviar para o Spooler
                    await Task.Run(() => RawPrinterHelper.EnviarString(cfg.NomeSpooler, zpl, cfg.TimeoutMs), ct).ConfigureAwait(false);
                    LogService.Info($"Enviado via Spooler → '{cfg.NomeSpooler}'");
                }
                catch (Exception ex)
                {
                    // O Windows falha instantaneamente se a impressora não existe.
                    // Vamos calcular quanto tempo falta para chegar no timeout configurado.
                    long tempoDecorrido = stopwatch.ElapsedMilliseconds;
                    long tempoFaltante = cfg.TimeoutMs - tempoDecorrido;

                    // Se o erro foi mais rápido que o timeout, espera o tempo restante (ex: os 5 segundos)
                    if (tempoFaltante > 0 && !(ex is OperationCanceledException))
                    {
                        LogService.Info($"Falha rápida no Spooler detectada. Aguardando {tempoFaltante}ms para respeitar o timeout...");
                        await Task.Delay((int)tempoFaltante, ct).ConfigureAwait(false);
                    }

                    // Repassa o erro para a tela principal exibir o MessageBox
                    throw new Exception($"Falha no Spooler: {ex.Message}", ex);
                }
            }
        }
    }
}