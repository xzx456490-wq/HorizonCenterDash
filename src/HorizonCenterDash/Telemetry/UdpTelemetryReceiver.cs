using System.Net;
using System.Net.Sockets;

namespace HorizonCenterDash.Telemetry;

public sealed class UdpTelemetryReceiver : IAsyncDisposable
{
    private readonly UdpClient client;
    private bool disposed;

    public UdpTelemetryReceiver(string listenAddress, int port)
    {
        if (!IPAddress.TryParse(listenAddress, out var address) || !IPAddress.IsLoopback(address))
        {
            throw new ArgumentException("Only a loopback listen address is allowed.", nameof(listenAddress));
        }

        client = new UdpClient(AddressFamily.InterNetwork);
        client.Client.Bind(new IPEndPoint(address, port));
        LocalPort = ((IPEndPoint)client.Client.LocalEndPoint!).Port;
    }

    public event EventHandler<ForzaTelemetry>? TelemetryReceived;

    public int LocalPort { get; }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var result = await client.ReceiveAsync(cancellationToken).ConfigureAwait(false);
                if (ForzaPacketParser.TryParse(result.Buffer, out var telemetry))
                {
                    TelemetryReceived?.Invoke(this, telemetry);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (disposed)
        {
        }
    }

    public ValueTask DisposeAsync()
    {
        disposed = true;
        client.Dispose();
        return ValueTask.CompletedTask;
    }
}