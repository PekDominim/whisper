using NAudio.Wave;
using System.Net;
using System.Text;
using System.Threading.Channels;
using Whisper.net;



var recorder = new WasapiRecorderBuilder()
    .WithFormat(new WaveFormat(16000, 16, 1))
    .Build();
var channel = Channel.CreateBounded<byte[]>(
    new BoundedChannelOptions(4)
    {
        FullMode = BoundedChannelFullMode.DropNewest,
        SingleWriter = true,
        SingleReader = true
    });

if (!File.Exists("ggml-base.bin"))
{

    using (var client = new WebClient())
    {
        client.DownloadFile("https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin", "ggml-base.bin");
    }
}

using var whisperFactory = WhisperFactory.FromPath("ggml-base.bin");

using var processor = whisperFactory.CreateBuilder()
    .WithLanguage("hu")
    .WithPrompt("fehér, fekete, vörös, zöld, sárga, kék, barna, lila, rózsaszín, narancssárga, szürke")
    .Build();
MemoryStream ms = new MemoryStream();
ms.Position = 44;

recorder.DataAvailable += (buffer, flags, devicePosition, qpcPosition) =>
{
    byte[] aray = buffer.ToArray();
    ms.Write(aray, 0, aray.Length);

    if (ms.Length > 96000 + 44)
    {
        // SpeechCheck(ms);
        Console.WriteLine(ms.Length);
        WriteWavHeader(ms, sampleRate: 16000, channels: 1, bitsPerSample: 16);
        byte[] wavData = ms.ToArray();
        channel.Writer.TryWrite(wavData);
        ms.SetLength(0);
        ms.Position = 44;
    }
};
var transcriptionTask = trasnciptAudio();

recorder.StartRecording();
Console.WriteLine("ELindúlt");






Console.WriteLine("lol");
async Task trasnciptAudio()
{
    await foreach (byte[] output in channel.Reader.ReadAllAsync())
    {
        using MemoryStream porcessabledata = new MemoryStream(output);
        await foreach (var result in processor.ProcessAsync(porcessabledata))
        {
            Console.WriteLine($"{result.Start}->{result.End}: {result.Text}");
        }
    }
}

await transcriptionTask;
void WriteWavHeader(MemoryStream stream, int sampleRate, short channels, short bitsPerSample)
{
    short blockAlign = (short)(channels * (bitsPerSample / 8));
    int dataLength = (int)(stream.Length - 44);
    int byteRate = sampleRate * blockAlign;
    int subChunk2Size = dataLength;
    int chunkSize = 36 + subChunk2Size;

    stream.Position = 0;
    using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
    writer.Write(Encoding.ASCII.GetBytes("RIFF"));
    writer.Write(chunkSize);
    writer.Write(Encoding.ASCII.GetBytes("WAVE"));

    writer.Write(Encoding.ASCII.GetBytes("fmt "));
    writer.Write(16);
    writer.Write((short)1);
    writer.Write(channels);
    writer.Write(sampleRate);
    writer.Write(byteRate);
    writer.Write(blockAlign);
    writer.Write(bitsPerSample);

    writer.Write(Encoding.ASCII.GetBytes("data"));
    writer.Write(subChunk2Size);
    writer.Flush();
    stream.Position = 0;

}
void SpeechCheck(MemoryStream stream)
{
    int offset = 44;
    byte[] bytes = stream.ToArray();
    short[] Shortaray = new short[(bytes.Length - 44) / 2];
    for (int i = 0; i < Shortaray.Length; i += 1)
    {
        Shortaray[i] = BitConverter.ToInt16(bytes, i * 2 + offset);

    }

    int chunksize = 400;
    int overlap = 240;
    int shiftimes = (Shortaray.Length) % 160;
    int jstart = 0;

    //chunk eleme: /32768 aztán sqr
    //chunk: elemek átlaga majd gyökvonás

    double[] chunk = new double[chunksize];

    for (int j = jstart; )
        for (int i = 0; i < chunksize; i += 1)
        {
            chunk[i] = Math.Pow((Shortaray[i] / 32768), 2);
        }
}








