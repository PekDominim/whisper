using NAudio.Wave;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Channels;
using Whisper.net;

const string ModelFileName = "ggml-small.bin";
using var audioFile = new AudioFileReader("assets/dlmusic.mp3");
using var outputDevice = new WaveOut();
const string ModelDownloadUrl = $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/{ModelFileName}";
Console.OutputEncoding = Encoding.UTF8;
var recorder = new WasapiRecorderBuilder()
    .WithFormat(new WaveFormat(16000, 16, 1))
    .Build();
var channel = Channel.CreateBounded<byte[]>(
    new BoundedChannelOptions(1)
    {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleWriter = true,
        SingleReader = true
    });

if (!File.Exists(ModelFileName))
{
    Console.WriteLine("A program működéséhez szükséges elemek egy része nem található.");
    Console.WriteLine("Szeretnéd letölteni? (nincs tényleges választásod, a program enélkül nem működik)");
    Console.WriteLine("A letöltéshez nyomj entert, a kilépéshez bármi mást");
    var choive = Console.ReadKey().Key;
    if (choive != ConsoleKey.Enter)
    {
        Console.Clear();
        using (StreamReader sr = new StreamReader("assets/finger.txt", Encoding.UTF8))
        {
            Console.WriteLine(sr.ReadToEnd());
        }
        Environment.Exit(0);
    }
    Console.WriteLine("Letöltés folyamatban, ez néhány percet vehet igénybe. (de elvileg nem fog)");
    audioFile.Volume = 0.4f;
    outputDevice.Init(audioFile);
    outputDevice.Play();
    using (var client = new WebClient())
    {
        client.DownloadFile(ModelDownloadUrl, ModelFileName);  //dont forget to replace it with httpclient and add status bar
    }
    Console.WriteLine("Letöltés kész");
    outputDevice.Stop();
    Task.Delay(1500).Wait();
}

using var whisperFactory = WhisperFactory.FromPath(ModelFileName);

using var processor = whisperFactory.CreateBuilder()
    .WithLanguage("hu")
    .WithThreads(Environment.ProcessorCount/2)
    .WithPrompt("fehér, fekete, piros, zöld, sárga, kék, barna, lila, rózsaszín, narancssárga, szürke")
    .Build();
MemoryStream ms = new MemoryStream();
ms.Position = 44;

recorder.DataAvailable += (buffer, flags, devicePosition, qpcPosition) =>
{
    byte[] aray = buffer.ToArray();
    ms.Write(aray, 0, aray.Length);

    if (ms.Length > 48000 + 44)
    {
        if (SpeechCheck(ms))
        {
            Console.WriteLine(ms.Length);
            WriteWavHeader(ms, sampleRate: 16000, channels: 1, bitsPerSample: 16);
            byte[] wavData = ms.ToArray();
            channel.Writer.TryWrite(wavData);
        }
        
        ms.SetLength(0);
        ms.Position = 44;
    }
};
var transcriptionTask = trasnciptAudio();

recorder.StartRecording();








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
bool SpeechCheck(MemoryStream stream)
{
    int offset = 44;
    byte[] bytes = stream.ToArray();
    short[] Shortaray = new short[(bytes.Length - 44) / 2];
    for (int i = 0; i < Shortaray.Length; i += 1)
    {
        Shortaray[i] = BitConverter.ToInt16(bytes, i * 2 + offset);

    }

    int chunksize = 400;
    int overlap = 160;
    int step = chunksize - overlap; //240
    int chunkamout = 0;
    double chunkaverage = 0;
    int pspeach = 0;
    

    chunkamout = (int)Math.Ceiling((double)(Shortaray.Length - overlap) / step);

    //chunk eleme: /32768 aztán sqr
    //chunk: elemek átlaga majd gyökvonás

    double[] chunk = new double[chunksize];

    for (int j = 0; j < chunkamout; j++)
    {
        Array.Clear(chunk, 0, chunksize);
        int start = j * step;

        for (int i = 0; i < chunksize && (start + i) < Shortaray.Length; i += 1)
        {
            chunk[i] = Math.Pow(Shortaray[start + i] / 32768.0, 2);
        }
        chunkaverage = Math.Sqrt(chunk.Average());
        
        if (chunkaverage > 0.004)
        {
            pspeach += 1;
        }

    }
    if ((double)pspeach / chunkamout > 0.06)
    {
        return true;
    }
    return false;
}







