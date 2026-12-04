using NAudio.Wave;
using Whisper.net;
int number = 0;
var recorder = new WasapiRecorderBuilder()
    .WithFormat(new WaveFormat(16000, 16, 1))
    .Build();
var writer = new WaveFileWriter("recorded.wav", recorder.WaveFormat);

recorder.DataAvailable += (buffer, flags, devicePosition, qpcPosition) =>
{
    writer.Write(buffer);   // WaveFileWriter has a ReadOnlySpan<byte> overload
};

recorder.RecordingStopped += (s, a) =>
{
    writer.Dispose();
    writer = null;
    recorder.Dispose();
};

recorder.StartRecording();
Console.WriteLine("ELindúlt");
while (number < 5)
{
    Console.WriteLine("lol");
    Task.Delay(1000).Wait();
    number++;

}
recorder.StopRecording();
Console.ReadKey();

using var whisperFactory = WhisperFactory.FromPath("ggml-base.bin");

using var processor = whisperFactory.CreateBuilder()
    .WithLanguage("auto")
    .Build();

using var fileStream = File.OpenRead("C:/Users/User/source/repos/whisper/bin/Debug/net10.0-windows/recorded.wav");

await foreach (var result in processor.ProcessAsync(fileStream))
{
    Console.WriteLine($"{result.Start}->{result.End}: {result.Text}");
}