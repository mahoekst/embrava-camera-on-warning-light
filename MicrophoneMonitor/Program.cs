using MicrophoneMonitor;

if (args.Length > 0 && (args.Length != 1 || args[0] != "--once"))
{
    Console.Error.WriteLine("Usage: MicrophoneMonitor [--once]");
    return 1;
}

var once = args.Length == 1;
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

Console.WriteLine("Monitoring audio capture sessions. Press Ctrl+C to stop.");
Console.WriteLine("An active session does not necessarily mean audio is being transmitted.");
var reporter = new MicrophoneStateReporter(new MicrophoneUsageReader().Read, Console.Out, Console.Error);
while (!stop.IsCancellationRequested)
{
    var succeeded = reporter.Check();
    if (once) return succeeded ? 0 : 1;
    stop.Token.WaitHandle.WaitOne(TimeSpan.FromSeconds(2));
}
return 0;
