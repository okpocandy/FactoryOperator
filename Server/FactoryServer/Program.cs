using System.Net;
using System.Net.WebSockets;
using System.Text.Json;

var builder = WebApplication.CreateSlimBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 5186));
var app = builder.Build();
app.UseWebSockets();
var json = new JsonSerializerOptions { IncludeFields = true };
var feeder = new FeederState { supply = true };
CellFrame? latest = null;
int connected = 0;
object gate = new();

app.MapGet("/state", () =>
{
    lock (gate)
        return Results.Text(JsonSerializer.Serialize(new { connected = connected != 0, feeder, latest }, json),
            "application/json");
});

app.Map("/cell", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest || context.Request.Headers.ContainsKey("Origin"))
    {
        context.Response.StatusCode = 400;
        return;
    }
    if (Interlocked.CompareExchange(ref connected, 1, 0) != 0)
    {
        context.Response.StatusCode = 409;
        return;
    }
    try
    {
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var buffer = new byte[4096];
        while (socket.State == WebSocketState.Open)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            int count = 0;
            ValueWebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(buffer.AsMemory(count), timeout.Token);
                if (result.MessageType != WebSocketMessageType.Text) return;
                count += result.Count;
                if (count == buffer.Length && !result.EndOfMessage) return;
            } while (!result.EndOfMessage);

            var frame = JsonSerializer.Deserialize<CellFrame>(buffer.AsSpan(0, count), json);
            if (frame == null) return;
            byte[] reply;
            lock (gate)
            {
                feeder.sequence++;
                feeder.utcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                feeder.commandId = frame.commandId;
                feeder.accepted = frame.cellId == "A01-A02" && !string.IsNullOrEmpty(frame.phase)
                    && frame.a01?.Length == 6 && frame.a02?.Length == 6;
                if (feeder.accepted)
                {
                    latest = frame;
                    if (!string.IsNullOrEmpty(frame.commandId)) feeder.supply = frame.supply;
                }
                reply = JsonSerializer.SerializeToUtf8Bytes(feeder, json);
            }
            await socket.SendAsync(reply, WebSocketMessageType.Text, true, timeout.Token);
        }
    }
    catch (OperationCanceledException) { }
    catch (WebSocketException) { }
    catch (JsonException) { }
    finally { Interlocked.Exchange(ref connected, 0); }
});

app.Run();
