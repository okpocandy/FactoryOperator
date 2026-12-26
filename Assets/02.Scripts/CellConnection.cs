using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

// One request in flight. Await continuations return to Unity's main thread.
public sealed class CellConnection
{
    static readonly Uri Endpoint = new Uri("ws://127.0.0.1:5186/cell");
    readonly CellFrame frame = new CellFrame();
    readonly byte[] buffer = new byte[1024];
    CancellationTokenSource session;
    public bool Enabled => session != null;
    public bool Connected { get; private set; }
    public bool Locked => Enabled && (!Connected || frame.commandId.Length != 0);
    public string Status => !Enabled ? "LOCAL" : !Connected ? "OFFLINE" :
        Locked ? "PENDING" : "LINKED";

    public void Start(AssemblyCell cell)
    {
        if (Enabled) return;
        session = new CancellationTokenSource();
        _ = Run(cell, session.Token);
    }

    public void Stop()
    {
        session?.Cancel();
        session?.Dispose();
        session = null;
        Connected = false;
        frame.commandId = "";
    }

    public void RequestSupply(bool enabled)
    {
        if (!Connected || Locked) return;
        frame.supply = enabled;
        frame.commandId = Guid.NewGuid().ToString("N");
    }

    async Task Run(AssemblyCell cell, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var socket = new ClientWebSocket();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(2000);
                await socket.ConnectAsync(Endpoint, timeout.Token);
                while (!token.IsCancellationRequested)
                {
                    timeout.CancelAfter(2000);
                    Capture(cell);
                    byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(frame));
                    string sent = frame.commandId;
                    await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text,
                        true, timeout.Token);
                    int size = 0;
                    WebSocketReceiveResult part;
                    do
                    {
                        if (size == buffer.Length) throw new WebSocketException();
                        part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, size, buffer.Length - size),
                            timeout.Token);
                        if (part.MessageType != WebSocketMessageType.Text) throw new WebSocketException();
                        size += part.Count;
                    } while (!part.EndOfMessage);
                    token.ThrowIfCancellationRequested();
                    var reply = JsonUtility.FromJson<FeederState>(Encoding.UTF8.GetString(buffer, 0, size));
                    if (reply == null || !reply.accepted || reply.commandId != sent)
                        throw new WebSocketException();
                    Connected = true;
                    // A key press may have queued a new command while this snapshot was in flight.
                    if (frame.commandId == sent)
                    {
                        frame.commandId = "";
                        if (cell.SupplyEnabled != reply.supply) cell.ToggleSupply();
                    }
                    await Task.Delay(100, token);
                }
            }
            catch (Exception ex) when (ex is WebSocketException || ex is OperationCanceledException ||
                                       ex is System.IO.IOException || ex is ArgumentException)
            {
                if (token.IsCancellationRequested) return;
                Connected = false;
                await Task.Delay(1000, token);
            }
        }
    }

    void Capture(AssemblyCell cell)
    {
        frame.phase = cell.Current.ToString();
        frame.waitingFor = cell.WaitingFor ?? "";
        frame.paused = cell.Paused;
        frame.manual = cell.robot.Manual || cell.inspector.Manual;
        frame.chassis = cell.AtStation;
        frame.stock = cell.Stock;
        frame.grip = cell.Gripped;
        frame.seated = cell.Seated;
        frame.loaderHome = cell.LoaderHome;
        frame.scannerHome = cell.ScannerHome;
        frame.passed = cell.Passed;
        if (frame.commandId.Length == 0) frame.supply = cell.SupplyEnabled;
        for (int i = 0; i < 6; i++)
        {
            frame.a01[i] = cell.robot.Degrees(i);
            frame.a02[i] = cell.inspector.Degrees(i);
        }
    }
}
