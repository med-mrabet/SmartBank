using Microsoft.AspNetCore.SignalR.Client;

// Usage: dotnet run -- <jwt> [hubUrl]
// The JWT is the "token" returned by the login endpoint; it can also come from SMARTBANK_TOKEN.
// The hub only sends a user their own notifications, so a token is required.
string? token = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("SMARTBANK_TOKEN");
string hubUrl = args.Length > 1 ? args[1] : "http://localhost:5056/hubs/notification";

if (string.IsNullOrWhiteSpace(token))
{
    Console.WriteLine("Missing JWT. Pass it as the first argument or set SMARTBANK_TOKEN.");
    return;
}

var hubConnection = new HubConnectionBuilder()
    .WithUrl(hubUrl, options => options.AccessTokenProvider = () => Task.FromResult<string?>(token))
    .WithAutomaticReconnect()
    .Build();

// "Receivenotification" is the method the server's NotificationHub sends: (message, title)
hubConnection.On<string, string>("Receivenotification", (message, title) =>
{
    Console.WriteLine($"Message received--> Message: {message} Title: {title}");
});

try
{
    // Start the connection
    hubConnection.StartAsync().Wait();
    Console.WriteLine("SignalR connection started.");
}
catch (Exception ex)
{
    Console.WriteLine($"Error connecting to SignalR: {ex.Message}");
    throw;
}
//Create a cancellation token to stop the connection
CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
//hubConnection.StopAsync().Wait();
var cancellationToken = cancellationTokenSource.Token;
// Handle Ctrl+C to gracefully shut down the application
Console.CancelKeyPress += (sender, a) =>
{
    a.Cancel = true;
    Console.WriteLine("Stopping SignalR connection...");
    cancellationTokenSource.Cancel();
};
try
{
    // Keep the application running until it is cancelled
    await Task.Delay(Timeout.Infinite, cancellationToken);
}
catch (TaskCanceledException)
{
}
// Stop the connection gracefully
await hubConnection.StopAsync();

Console.WriteLine("SignalR connection closed.");