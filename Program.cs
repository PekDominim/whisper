using NAudio.Wave;
using System.Net;
using System.Text;
using System.Threading.Channels;
using Whisper.net;
using Spectre.Console;
using Spectre.Console.Rendering;
using Ceras;



const string ModelFileName = "ggml-small.bin";
using var audioFile = new AudioFileReader("assets/dlmusic.mp3");
const string ModelDownloadUrl = $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/{ModelFileName}";
Console.OutputEncoding = Encoding.UTF8;
bool intro = true;
Soundtrack soundtrack = new Soundtrack();
bool settingsout = true;
var ceras = new CerasSerializer();
Dictionary<string, object> data;
if (!File.Exists("data.dll"))
{
    data = new Dictionary<string, object>
    {
        ["settings"] = new Dictionary<string, object>
        {
            ["volume"] = new Dictionary<string, object>
            {
                ["soundtrack"] = 0.4f,
                ["sfx"] = 0.8f
            }
        }
    };
File.WriteAllBytes("data.dll", ceras.Serialize(data));
}
else
{
     data = ceras.Deserialize<Dictionary<string, object>>(File.ReadAllBytes("data.dll"));
}

var settings = (Dictionary<string, object>)data["settings"];
var volume = (Dictionary<string, object>)settings["volume"];




modeldowloader();
while (true)
{
    settingsout = true;
    switch (showmenu("mastermind", new string[] { "START", "OPTIONS", "OUT" }))
    {
        case 0: // START
            switch (showmenu("mode", new string[] { "MASTERMIND", "SZÍNÖZÖN", "BACK" }, Color.Orange1))
            {
                case 0:
                    // MASTERMIND 
                    Mastermind();
                    break;
                case 1:
                    // SZÍNÖZÖN 
                    break;
                case 2:
                    // FŐMENÜ
                    break;
            }
            break;

        case 1: // OPTIONS
            while (settingsout)
            {
                switch (showmenu("options", new string[] { "AUDIO", "OUT" }, Color.Gray))
                {
                    case 0:

                        showsettings("AUDIO", (Dictionary<string, object>)((Dictionary<string, object>)data["settings"])["volume"], 0.1f, Color.Red, 
                            (name, value)=>
                            {
                                if (name == "soundtrack")
                                {
                                    soundtrack.SetVolume((float)value);
                                }
                            });
                        break;
                    case 1:
                        // FŐMENÜ
                        settingsout = false;
                        break;
                }
            }
            break;

        case 2: // OUT
            
            Environment.Exit(0);
            break;
    }
}









int showmenu(string title, string[] options, Color color=default)
{
    string keypress = "";
    int indexNumber = 0;
    soundtrack.Play("assets/menu.mp3", 0.4f);
    string[] colorlist = new string[] { 
        "[Cyan on Red]",
        "[Magenta on Green]",
        "[Yellow on Blue]",
        "[Blue3 on Orange1]",
        "[BlueViolet on Yellow]",
        "[Green1 on Purple]",
        "[Green3 on Magenta]",
        "[Red3 on Cyan]",
        "[Maroon on Teal]",
        "[Navy on Olive]",
        "[Teal on Maroon]",
        "[DarkOrange on Navy]",
        "[DarkBlue on Gold1]",
        "[Gray23 on Silver]",
        "[Gray15 on White]" };
    int currentcolor = 0;
    var shadow = FigletFont.Load("Ansii-shadow.flf");
    var headline = new FigletText(shadow, title.ToUpper())
    {
        Justification = Justify.Center
        
    };


    var layout = new Layout("Root")
    .SplitRows(
        new Layout("Header").Size(8),
        new Layout("Menu"));

    layout["Header"].Update(headline
        );

    layout["Menu"].Update(new Markup(string.Empty)
         );

    IRenderable Menu()
    {
        var rows = new List<string>();
        for (int i = 0; i < options.Length; i++)
        {
            if (indexNumber == i)
            {
                rows.Add($"{colorlist[currentcolor]} > {options[i]} < [/]");
                
            }
            else
            {
                rows.Add($"   {options[i]}   ");
            }
        }
        return Align.Center(new Markup(string.Join("\n", rows)), VerticalAlignment.Top);
    }









    AnsiConsole.Live(layout)
        .Start(ctx =>
        {
            double phase = 0;

            if (intro)
            {
                for (byte i = 0; i < 255; i++)
                {
                    headline.Color = new Color(i, i, i);
                    Thread.Sleep(1);
                    ctx.Refresh();

                }
                intro = false;
            }
            

            while (true)
            {
                if (color == default)
                {
                    byte r = (byte)(Math.Sin(phase) * 127 + 128);
                    byte g = (byte)(Math.Sin(phase + 2 * Math.PI / 3) * 127 + 128);
                    byte b = (byte)(Math.Sin(phase + 4 * Math.PI / 3) * 127 + 128);

                    headline.Color = new Color(r, g, b);
                }

                if (Console.KeyAvailable)
                {
                    playSound("assets/key_press.mp3");
                    currentcolor++;
                    if (currentcolor > colorlist.Length - 1)
                    {
                        currentcolor = 0;
                    }
                    keypress = Convert.ToString(Console.ReadKey(true).Key);
                    if (keypress== "UpArrow")
                    {
                        indexNumber -= 1;
                        if (indexNumber < 0)
                        {
                            indexNumber = options.Length - 1;
                        }
                    }
                    if (keypress == "DownArrow")
                    {
                        indexNumber +=1;
                        if (indexNumber > options.Length - 1)
                        {
                            indexNumber = 0;
                        }
                    }
                    if (keypress == "Enter")
                    {
                        break;
                    }
                }
                layout["Menu"].Update(Menu());
                ctx.Refresh();

                phase += 0.08;
                Thread.Sleep(40);
            }

            
        });
    
    Console.Clear();
    return indexNumber;
}





void modeldowloader()
{
    string[] neededfiles = new string[]
    {
        ModelFileName, "Ansii-shadow.flf","Ansii-compact.flf"
    };
    bool thereismissingfiles = false;
    foreach (string element in neededfiles)
    {
        if (!File.Exists(element))
        {
            thereismissingfiles = true;
        }
    }
    if (thereismissingfiles)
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
        soundtrack.Play("assets/dlmusic.mp3", 0.4f);

        using (var client = new WebClient())
        {
            client.DownloadFile(ModelDownloadUrl, ModelFileName);  //dont forget to replace it with httpclient and add status bar
            client.DownloadFile("https://raw.githubusercontent.com/xero/figlet-fonts/refs/heads/main/ANSI%20Shadow.flf", "Ansii-shadow.flf");  
            client.DownloadFile("https://raw.githubusercontent.com/patorjk/figlet.js/refs/heads/main/fonts/ANSI%20Compact.flf", "Ansii-compact.flf");  

        }
        Console.WriteLine("Letöltés kész");
        soundtrack.Stop();
        Task.Delay(1500).Wait();
    }
}

void Mastermind()
{
    const int codeLength = 4;
    const int maxAttempts = 10;

    // Same Hungarian color names as the Whisper prompt, so voice input can map onto them later
    (string name, string style)[] palette =
    {
        ("piros",   "red"),
        ("zöld",    "green"),
        ("sárga",   "yellow"),
        ("kék",     "dodgerblue1"),
        ("lila",    "mediumpurple1"),
        ("narancs", "orange1"),
    };
    int colorCount = palette.Length;

    int[] code = new int[codeLength];
    for (int i = 0; i < codeLength; i++)
        code[i] = Random.Shared.Next(colorCount);

    int[] current = new int[codeLength];
    Array.Fill(current, -1); // -1 = empty slot
    var history = new List<(int[] guess, int exact, int misplaced)>();
    int cursor = 0;
    bool finished = false;
    bool quit = false;
    string status = "";
    double phase = 0;

    soundtrack.Play("assets/menu.mp3", 0.4f);

    var headline = new FigletText(FigletFont.Load("Ansii-compact.flf"), "MASTERMIND")
    {
        Justification = Justify.Center
    };

    var layout = new Layout("Root")
        .SplitRows(
            new Layout("Header").Size(5),
            new Layout("Board"),
            new Layout("Status").Size(4));
    layout["Header"].Update(headline);

    string legend = string.Join("  ", palette.Select((p, i) => $"[{p.style}]{i + 1} {p.name}[/]"));

    // ---------- helpers ----------

    string Peg(int c, bool selected = false)
    {
        string peg = c < 0 ? "[grey]○[/]" : $"[{palette[c].style}]●[/]";
        return selected ? $"[on grey30] {peg} [/]" : $" {peg} ";
    }

    string Feedback(int exact, int misplaced)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < codeLength; i++)
        {
            if (i < exact) sb.Append("[white]●[/] ");              // right color, right place
            else if (i < exact + misplaced) sb.Append("[white]○[/] "); // right color, wrong place
            else sb.Append("[grey]·[/] ");
        }
        return sb.ToString();
    }

    (int exact, int misplaced) Score(int[] guess)
    {
        bool[] codeUsed = new bool[codeLength];
        bool[] guessUsed = new bool[codeLength];
        int exact = 0, misplaced = 0;

        // Pass 1: exact matches
        for (int i = 0; i < codeLength; i++)
        {
            if (guess[i] == code[i])
            {
                exact++;
                codeUsed[i] = true;
                guessUsed[i] = true;
            }
        }
        // Pass 2: right color, wrong place (each code peg used at most once)
        for (int i = 0; i < codeLength; i++)
        {
            if (guessUsed[i]) continue;
            for (int j = 0; j < codeLength; j++)
            {
                if (!codeUsed[j] && guess[i] == code[j])
                {
                    misplaced++;
                    codeUsed[j] = true;
                    break;
                }
            }
        }
        return (exact, misplaced);
    }

    IRenderable Board()
    {
        var rows = new List<string>();

        string secret = finished
            ? string.Join("", code.Select(c => Peg(c)))
            : string.Join("", code.Select(_ => " [grey]?[/] "));
        rows.Add($"[grey]KÓD[/]  {secret}");
        rows.Add("");

        for (int a = 0; a < maxAttempts; a++)
        {
            string label = $"[grey]{a + 1,2}.[/]";
            if (a < history.Count)
            {
                var h = history[a];
                rows.Add($"{label} {string.Join("", h.guess.Select(c => Peg(c)))} {Feedback(h.exact, h.misplaced)}");
            }
            else if (a == history.Count && !finished)
            {
                string slots = string.Join("", current.Select((c, i) => Peg(c, i == cursor)));
                rows.Add($"{label} {slots} {Feedback(0, 0)}");
            }
            else
            {
                string empty = string.Join("", Enumerable.Repeat(" [grey]·[/] ", codeLength));
                rows.Add($"{label} {empty} {Feedback(0, 0)}");
            }
        }

        var panel = new Panel(new Markup(string.Join("\n", rows)))
        {
            Border = BoxBorder.Rounded,
            Expand = false
        };
        return Align.Center(panel, VerticalAlignment.Top);
    }

    // ---------- main loop ----------

    AnsiConsole.Live(layout)
        .Start(ctx =>
        {
            while (!quit)
            {
                // rainbow header, same as the menus
                byte r = (byte)(Math.Sin(phase) * 127 + 128);
                byte g = (byte)(Math.Sin(phase + 2 * Math.PI / 3) * 127 + 128);
                byte b = (byte)(Math.Sin(phase + 4 * Math.PI / 3) * 127 + 128);
                headline.Color = new Color(r, g, b);

                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;
                    playSound("assets/key_press.mp3");

                    if (finished)
                    {
                        if (key == ConsoleKey.Enter || key == ConsoleKey.Escape)
                            quit = true;
                    }
                    else
                    {
                        switch (key)
                        {
                            case ConsoleKey.LeftArrow:
                                cursor = (cursor + codeLength - 1) % codeLength;
                                break;

                            case ConsoleKey.RightArrow:
                                cursor = (cursor + 1) % codeLength;
                                break;

                            case ConsoleKey.UpArrow:
                                current[cursor] = (current[cursor] + 1) % colorCount;
                                status = "";
                                break;

                            case ConsoleKey.DownArrow:
                                current[cursor] = current[cursor] < 0
                                    ? colorCount - 1
                                    : (current[cursor] + colorCount - 1) % colorCount;
                                status = "";
                                break;

                            case ConsoleKey.Escape:
                                quit = true;
                                break;

                            case ConsoleKey.Enter:
                                {
                                    if (current.Contains(-1))
                                    {
                                        status = "[red]Minden mezőt ki kell tölteni![/]";
                                        break;
                                    }

                                    var (exact, misplaced) = Score(current);
                                    history.Add((current.ToArray(), exact, misplaced));
                                    Array.Fill(current, -1);
                                    cursor = 0;
                                    status = "";

                                    if (exact == codeLength)
                                    {
                                        finished = true;
                                        status = $"[green]Gratulálok! {history.Count}. tippre kitaláltad![/] [grey]ENTER - vissza[/]";
                                    }
                                    else if (history.Count == maxAttempts)
                                    {
                                        finished = true;
                                        status = "[red]Elbasztad![/] [grey]A kód a felső sorban. ENTER - vissza[/]";
                                    }
                                    break;
                                }

                            default:
                                int n = key is >= ConsoleKey.D1 and <= ConsoleKey.D9 ? key - ConsoleKey.D1
                                      : key is >= ConsoleKey.NumPad1 and <= ConsoleKey.NumPad9 ? key - ConsoleKey.NumPad1
                                      : -1;
                                if (n >= 0 && n < colorCount)
                                {
                                    current[cursor] = n;
                                    cursor = (cursor + 1) % codeLength;
                                    status = "";
                                }
                                break;
                        }
                    }
                }

                layout["Board"].Update(Board());
                layout["Status"].Update(Align.Center(
                    new Markup($"{status}\n{legend}\n[grey]←→ mező   ↑↓ szín   1-{colorCount} gyors választás   ENTER tipp   ESC kilépés[/]"),
                    VerticalAlignment.Top));
                ctx.Refresh();

                phase += 0.08;
                Thread.Sleep(40);
            }
        });

    Console.Clear();
}















async Task voicerec()
{var recorder = new WasapiRecorderBuilder()
    .WithFormat(new WaveFormat(16000, 16, 1))
    .Build();
var channel = Channel.CreateBounded<byte[]>(
    new BoundedChannelOptions(1)
    {
        FullMode = BoundedChannelFullMode.DropOldest,
        SingleWriter = true,
        SingleReader = true
    });



using var whisperFactory = WhisperFactory.FromPath(ModelFileName);

using var processor = whisperFactory.CreateBuilder()
    .WithLanguage("hu")
    .WithThreads(Environment.ProcessorCount / 2)
    .WithPrompt("fehér, fekete, piros, zöld, sárga, kék, barna, lila, rózsaszín, narancs, szürke")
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

            if (chunkaverage > 0.055)
            {
                pspeach += 1;
            }

        }
        if ((double)pspeach / chunkamout > 0.25)
        {
            return true;
        }
        return false;
    }
}

void playSound(string path)
{
    var sound = new AudioFileReader(path);
    var sfxDevice = new WaveOut();
    sound.Volume = (float)volume["sfx"];
    sfxDevice.Init(sound);
    sfxDevice.Play();

   sfxDevice.PlaybackStopped += (sender, e) =>
    {
        sfxDevice.Dispose();
        sound.Dispose();
    };

}


int showsettings(string title, Dictionary<string, object> path, float increment, Color color = default, Action<string, float>? onValueChange = null)
{
    float max = increment*10;
    float variable = 0;
    string keypress = "";
    int indexNumber = 0;
    string[] options = new string[path.Count];
    for (int i = 0; i < path.Count; i++)
    {
        options[i] = path.Keys.ElementAt(i);
    }

    soundtrack.Play("assets/menu.mp3", 0.4f);
    string[] colorlist = new string[] {
        "[Cyan on Red]",
        "[Magenta on Green]",
        "[Yellow on Blue]",
        "[Blue3 on Orange1]",
        "[BlueViolet on Yellow]",
        "[Green1 on Purple]",
        "[Green3 on Magenta]",
        "[Red3 on Cyan]",
        "[Maroon on Teal]",
        "[Navy on Olive]",
        "[Teal on Maroon]",
        "[DarkOrange on Navy]",
        "[DarkBlue on Gold1]",
        "[Gray23 on Silver]",
        "[Gray15 on White]" };
    int currentcolor = 0;
    var shadow = FigletFont.Load("Ansii-shadow.flf");
    var headline = new FigletText(shadow, title.ToUpper())
    {
        Justification = Justify.Center
    };

    var layout = new Layout("Root")
    .SplitRows(
        new Layout("Header").Size(8),
        new Layout("Menu"));

    layout["Header"].Update(headline);

    layout["Menu"].Update(new Markup(string.Empty));

    IRenderable Menu()
    {
        var rows = new List<string>();
        for (int i = 0; i < options.Length; i++)
        {
            float value = Convert.ToSingle(path[options[i]]); 


            int filled = Math.Clamp((int)Math.Round(value / max * 10), 0, 10);
            string bar = new string('█', filled) + new string('▒', 10 - filled);

            if (indexNumber == i)
            {
                rows.Add(colorlist[currentcolor] + options[i] + bar + " " + value.ToString("0.##") + "[/]");
            }
            else
            {
                rows.Add(options[i] + bar + " " + value.ToString("0.##"));
            }
        }

        return Align.Center(new Markup(string.Join("\n", rows)), VerticalAlignment.Top);
    }

    AnsiConsole.Live(layout)
        .Start(ctx =>
        {
            while (true)
            {
                if (Console.KeyAvailable)
                {
                    
                    keypress = Convert.ToString(Console.ReadKey(true).Key);
                    if (keypress == "UpArrow")
                    {
                        currentcolor++;
                        if (currentcolor > colorlist.Length - 1)
                        {
                            currentcolor = 0;
                        }
                        indexNumber -= 1;
                        if (indexNumber < 0)
                        {
                            indexNumber = options.Length - 1;
                        }
                    }
                    if (keypress == "DownArrow")
                    {
                        indexNumber += 1;
                        currentcolor++;
                        if (currentcolor > colorlist.Length - 1)
                        {
                            currentcolor = 0;
                        }
                        if (indexNumber > options.Length - 1)
                        {
                            indexNumber = 0;
                        }
                    }
                    if (keypress == "LeftArrow")
                    {

                        variable = Convert.ToSingle(path[options[indexNumber]]) - increment;
                        if (variable < 0)
                        {
                            variable = 0;
                        }
                        path[options[indexNumber]] = (float)Math.Round(variable, 2);
                        onValueChange?.Invoke(options[indexNumber], (float)path[options[indexNumber]]);
                    }
                    if (keypress == "RightArrow")
                    {

                        variable = Convert.ToSingle(path[options[indexNumber]]) + increment;
                        if (variable > max)
                        {
                            variable = max;
                        }
                        path[options[indexNumber]] = (float)Math.Round(variable, 2);
                        onValueChange?.Invoke(options[indexNumber], (float)path[options[indexNumber]]);
                    }
                    if (keypress == "Enter")
                    {
                        File.WriteAllBytes("data.dll", ceras.Serialize(data));
                        break;
                    }
                    playSound("assets/key_press.mp3");
                }
                layout["Menu"].Update(Menu());
                ctx.Refresh();

                Thread.Sleep(40);
            }
        });

    Console.Clear();
    return indexNumber;
}









public class Soundtrack
{
    private WaveOut musicDevice;
    private AudioFileReader music;

    public void Play(string path, float volume= 0.4f)
    {
        if (musicDevice != null)
            return;
        music = new AudioFileReader(path);
        musicDevice = new WaveOut
        {
            Volume = volume
        };
        musicDevice.Init(music);
        
        musicDevice.PlaybackStopped += (sender, e) =>
        {
            musicDevice.Dispose();
            music.Dispose();
            musicDevice = null;
        };
        musicDevice.Play();
    }
    public void Stop()
    {
        musicDevice?.Stop();
    }
    public void SetVolume(float volume)
    {

            musicDevice.Volume = volume;
    }
}