using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace ZplLabelPrinter.Services
{
    public static class TcpPrinterService
    {
        public static async Task EnviarAsync(string ip, int porta, string zpl, int timeoutMs, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ip)) throw new ArgumentException("IP não informado.");
            byte[] bytes = Helpers.EncodingHelper.ZplEncoding.GetBytes(zpl);

            using (var cliente = new TcpClient())
            {
                try
                {
                    var connectTask = cliente.ConnectAsync(ip, porta);
                    var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs, ct)).ConfigureAwait(false);
                    if (completed != connectTask)
                        throw new TimeoutException($"Timeout ao conectar em {ip}:{porta} (>{timeoutMs} ms).");
                    await connectTask.ConfigureAwait(false);

                    using (var stream = cliente.GetStream())
                    {
                        await stream.WriteAsync(bytes, 0, bytes.Length, ct).ConfigureAwait(false);
                        await stream.FlushAsync(ct).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw new TimeoutException($"Operação cancelada ou tempo esgotado em {ip}:{porta}.");
                }
                catch (SocketException ex)
                {
                    throw new Exception($"Falha de rede em {ip}:{porta} — {ex.Message}", ex);
                }
            }
        }
    }
}