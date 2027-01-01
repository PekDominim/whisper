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
bool intro = false; //set this back to true
Soundtrack soundtrack = new Soundtrack();
bool settingsout = true;
Console.CursorVisible = false;


var config = new SerializerConfig();
config.Advanced.SkipCompilerGeneratedFields = false;

var ceras = new CerasSerializer(config);



Dictionary<string, object> data;
if (!File.Exists("data.dll"))
{
    data = new Dictionary<string, object>
    {
        ["settings"] = new Dictionary<string, object>
        {
            ["volume"] = new Dictionary<string, object>
            {
                ["soundtrack"] = 0.2f,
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

List<GameHistory> gameHistories;

if (File.Exists("history.dll"))
{
    gameHistories = ceras.Deserialize<List<GameHistory>>(File.ReadAllBytes("history.dll"));
}
else
{
    gameHistories = new List<GameHistory>();
}

generateFakeGames(10);
modeldowloader();
while (true)
{
    settingsout = true;
    switch (showmenu("mastermind", new string[] { "START", "OPTIONS", "STATS", "CONTROLLS", "OUT" }))
    {
        case 0: // START
            bool modeout = true;
            while (modeout)
            {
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
                        modeout = false;
                        break;
                }
            }
            break;

        case 1: // OPTIONS
            while (settingsout)
            {
                switch (showmenu("options", new string[] { "AUDIO", "OUT" }, Color.Gray))
                {
                    case 0:

                        showsettings("AUDIO", (Dictionary<string, object>)((Dictionary<string, object>)data["settings"])["volume"], 0.1f, Color.Red,
                            (name, value) =>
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

        case 2: // STATS
            bool statsout = true;
            while (statsout)
            {
                switch (ShowStats())
                {
                    case 0:
                        // PLAYS
                        displayGames();
                        break;
                    case 1:
                        // FŐMENÜ
                        statsout = false;
                        break;
                }
            }
            break;

        case 3: // CONTROLLS
            showControlls();
            break;

        case 4: // OUT

            Environment.Exit(0);
            break;
    }
}









int showmenu(string title, string[] options, Color color = default)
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
    var shadow = FigletFont.Load("assets/Ansii-shadow.flf");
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
                    if (keypress == "UpArrow")
                    {
                        indexNumber -= 1;
                        if (indexNumber < 0)
                        {
                            indexNumber = options.Length - 1;
                        }
                    }
                    if (keypress == "DownArrow")
                    {
                        indexNumber += 1;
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


int ShowStats()
{
    int index = 0;
    string[] options = { "PLAYS", "OUT" };
    playSound("assets/key_press.mp3");

    int wins = 0;
    foreach (var game in gameHistories)
    {
        if (game.Won)
            wins++;
    }

    string info = $"Games played: [bold]{gameHistories.Count}[/]\n" +
                  $"Games won: [bold green]{wins}[/]\n" +
                  $"Games lost: [bold red]{gameHistories.Count - wins}[/]";

    var headline = new FigletText(FigletFont.Load("assets/Ansii-shadow.flf"), "STATS")
    {
        Justification = Justify.Center,
        Color = Color.Green
    };

    var layout = new Layout("Root")
        .SplitRows(
            new Layout("Header").Size(8),
            new Layout("Menu"));
    layout["Header"].Update(headline);

    AnsiConsole.Live(layout)
        .Start(ctx =>
        {
            while (true)
            {
                string[] lines = new string[options.Length];

                for (int i = 0; i < options.Length; i++)
                {
                    if (i == index)
                        lines[i] = $"[black on white] > {options[i]} < [/]";
                    else
                        lines[i] = $"   {options[i]}   ";
                }

                layout["Menu"].Update(new Rows(
                    Align.Center(new Markup(info)),
                    new Text(""),
                    Align.Center(new Markup(string.Join("\n", lines)))));
                ctx.Refresh();

                var key = Console.ReadKey(true).Key;
                playSound("assets/key_press.mp3");

                if (key == ConsoleKey.UpArrow)
                    index = (index - 1 + options.Length) % options.Length;
                else if (key == ConsoleKey.DownArrow)
                    index = (index + 1) % options.Length;
                else if (key == ConsoleKey.Enter)
                    break;
            }
        });

    Console.Clear();
    return index;
}

void showControlls()
{
    AnsiConsole.Write(new FigletText(FigletFont.Load("assets/Ansii-shadow.flf"), "CONTROLLS")
    {
        Justification = Justify.Center,
        Color = Color.Purple
    });
    AnsiConsole.Write(new Align(new Rows(new Markup("Basic mastermind, you have to guess the secret code, you have 11 tries to do so. The secret code is a combination of 4 colors, and you can choose from 11 colors. After each guess, you will receive feedback on how many colors are correct and in the right position, and how many colors are correct but in the wrong position."), new Markup(""), new Markup("Controls:"), new Markup("Use the arrow keys to navigate through the menu and select options."), new Markup("Use the arrow keys to select a color for your guess."), new Markup("Press Spacebar to confirm your color selection."), new Markup("Press Backspace to remove your last color selection."), new Markup("Press Enter to submit your guess."), new Markup("May Hinata be with you <3")), HorizontalAlignment.Center));
    Console.ReadKey();
}
void modeldowloader()
{
    string[] neededfiles = new string[]
    {
        ModelFileName, "assets/Ansii-shadow.flf","Ansii-compact.flf"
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
        }
        Console.WriteLine("Letöltés kész");
        soundtrack.Stop();
        Task.Delay(1500).Wait();
    }
}

void displayGames(){
    string outcome;
    bool loop = true;
    int selectedGame = 0;
    var layout = new Layout("Root")
    .SplitColumns(
        new Layout("Left").Ratio(1),
        new Layout("Right").Ratio(2)
    );


    if (gameHistories.Count == 0)
    {
        AnsiConsole.Write(new Layout(new Align(new Rows(
        new Markup("You are like Romania"),
        new Markup("(you don't have a history)")),
        HorizontalAlignment.Center,
        VerticalAlignment.Middle)));
        
        Console.ReadKey();
        return;
    }
    AnsiConsole.Live(layout)
        .Start(ctx =>
        {
            while (loop)
            {

                if (Console.KeyAvailable)
                {
                    playSound("assets/key_press.mp3");
                    var key = Console.ReadKey(true);
                    switch (key.Key)
                    {
                        case ConsoleKey.UpArrow:
                            selectedGame--;
                            if (selectedGame < 0)
                                { selectedGame = gameHistories.Count - 1; }
                            break;

                        case ConsoleKey.DownArrow:
                            selectedGame++;
                            if (selectedGame > gameHistories.Count - 1) 
                               {selectedGame = 0; }
                                break;
                        case ConsoleKey.Enter:
                            loop = false;
                            break;
                        case ConsoleKey.Delete:
                            int hpos = 0;
                            var popup = new Layout("Root")
                                .SplitRows(
                                    new Layout("Top"),
                                    new Layout("Bottom")
                                        .SplitColumns(
                                            new Layout("BottomLeft"),
                                            new Layout("BottomRight")
                                        )
                                );
                            popup["Top"].Update(new Panel(new FigletText("YOU SURE?")
                            {
                                Justification = Justify.Center
                            }
                            .Color(Color.White)));
                            var panel = new Panel(
                                        new Align(
                                            new Panel(popup)
                                            {
                                                Width = 80,
                                                Height = 16
                                            },
                                            HorizontalAlignment.Center,
                                            VerticalAlignment.Middle
                                        )
                                    )
                                .Border(BoxBorder.Square)
                                .BorderColor(Color.White)
                                .Expand();
                                

                            
                            var centered = new Align(panel, HorizontalAlignment.Center, VerticalAlignment.Middle);

                            while (true) { 
                            if (Console.KeyAvailable)
                                {
                                    var key2 = Console.ReadKey(true).Key;
                                    if (key2 == ConsoleKey.RightArrow)
                                    {
                                        hpos++;
                                        if (hpos > 1)
                                            hpos = 0;
                                    }
                                    if (key2 == ConsoleKey.LeftArrow)
                                    {
                                        hpos--;
                                        if (hpos < 0)
                                            hpos = 1;
                                    }
                                    if (key2 == ConsoleKey.Enter)
                                    {
                                        if (hpos == 1)
                                        {
                                            gameHistories.Clear();
                                            File.WriteAllBytes("history.dll", ceras.Serialize(gameHistories));
                                            loop=false;
                                            return;
                                        }
                                        else
                                        {
                                            break;
                                        }
                                    }
                                }
                                if (hpos == 0)
                                {
                                    popup["BottomLeft"].Update((new Panel(new FigletText("YES")
                                    {
                                        Justification = Justify.Center
                                    }
                            .Color(Color.White))));
                                    popup["BottomRight"].Update((new Panel(new FigletText("NO")
                                    {
                                        Justification = Justify.Center
                                    }
                                    .Color(Color.Red))));
                                }
                                else
                                {
                                    popup["BottomLeft"].Update((new Panel(new FigletText("YES")
                                    {
                                        Justification = Justify.Center
                                    }
                            .Color(Color.Red))));
                                    popup["BottomRight"].Update((new Panel(new FigletText("NO")
                                    {
                                        Justification = Justify.Center
                                    }
                                    .Color(Color.White))));
                                }
                                    layout["Right"].Update(panel); 
                            ctx.Refresh();}         
                         break;

                    }
                }
                var rows = new List<IRenderable>();

                for (int i = 0; i < gameHistories.Count; i++)
                {
                    if (i == selectedGame)
                    {
                        rows.Add(new Markup($"[black on white] > {gameHistories[i].TimeStamp.ToString()} < [/]"));

                    }
                    else
                    {
                        rows.Add(new Markup(gameHistories[i].TimeStamp.ToString()));
                    }
                }
                    if (gameHistories[selectedGame].Won)
                    {
                        outcome = "[green]Won[/]";
                    }
                    else
                    {
                        outcome = "[red]Lost[/]";
                    }

                    layout["Left"].Update(
                        new Panel(new Rows(rows))
                            .Header("Games")
                            .Expand()

                    );
                    layout["Right"].Update(
                        new Panel(new Align(new Rows(
                        matchRender(gameHistories[selectedGame]), new Markup(outcome)),
                        HorizontalAlignment.Center,
                        VerticalAlignment.Middle)
                        )
                        .Header(" DELETE - Delete history ", Justify.Right)
                        .Expand());

                    ctx.Refresh();
                
            }
        });
}

void Mastermind()
{
    Color background = new Color(133, 68, 68);
    Color line = new Color(165, 100, 100);
    Color frame = new Color(53, 111, 112);

    Color[] balls = new Color[]
    {
        new Color(240, 240, 240), // fehér
        new Color(0, 0, 0),       // fekete
        new Color(240, 40, 40),   // piros
        new Color(50, 150, 60),   // zöld
        new Color(250, 235, 40),  // sárga
        new Color(35, 45, 200),   // kék
        new Color(85, 45, 10),    // barna
        new Color(150, 55, 155),  // lila
        new Color(250, 160, 165), // rózsaszín
        new Color(245, 145, 35),  // narancs
        new Color(150, 150, 150)  // szürke
    };

    Canvas board = new Canvas(30, 50); // width, height
    int vpos = 0;
    int hpos = 0;
    int linepos = 0;
    int?[][] playerChoice = new int?[11][];

    for (int i = 0; i < 11; i++)
    {
        playerChoice[i] = new int?[4];
    }
    int?[][] result = new int?[11][];

    for (int i = 0; i < 11; i++)
    {
        result[i] = new int?[4];
    }
    bool won = false;
    bool gameOver = false;
    int[] secret = new int[4];

    Random random = new Random();

    for (int i = 0; i < 4; i++)
    {
        secret[i] = random.Next(balls.Length);
    }
    int?[] evaluate(int?[] guess)
    {
        int?[] feedback = new int?[4];
        bool[] secretUsed = new bool[4];
        int index = 0;

        for (int i = 0; i < 4; i++)
        {
            if (guess[i].Value == secret[i])
            {
                feedback[index] = 2;
                index++;
                secretUsed[i] = true;
            }
        }
        for (int i = 0; i < 4; i++)
        {
            if (guess[i].Value == secret[i]) continue;

            for (int j = 0; j < 4; j++)
            {
                if (!secretUsed[j] && guess[i].Value == secret[j])
                {
                    feedback[index] = 1;
                    index++;
                    secretUsed[j] = true;
                    break;
                }
            }
        }
        return feedback;
    }
    void drawLine()
    {
        for (int i = 0; i < 49; i++)
        {
            board.SetPixel(0, i, background);
        }
        for (int i = 0; i < 3; i++)
        {
            board.SetPixel(0, 5+i+linepos*4, Color.Red);
        }
    }
    void drawIndicator(int linepos)
    {
        for (int i = 0; i < 3; i++)
        {
            board.SetPixel(0, 5 + i + linepos * 4, Color.Red);
        }
    }
    void drawBlank(int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {

                int actualX = x + offsetX * 4 + 1;
                int actualY = y + (offsetY) * 4;
                board.SetPixel(actualX, actualY, line);
            }
        }
    }
    void drawCorrect(int counter, int[] secret, int offsetX = 0, int offsetY = 0, bool gameover = false) 
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (x == 0 || x == 2 || y == 0 || y == 2)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    if (gameover)
                    {
                        board.SetPixel(actualX + 1, actualY + 1, balls[secret[counter]]);
                    }
                    else
                    {
                        board.SetPixel(actualX + 1, actualY + 1, background);

                    }
                }
            }
        }

        if (!gameover)
        {
            board.SetPixel(2 + (offsetX) * 4 + 1, 2 + (offsetY) * 4, Color.Red);
        }
        
    }
    void drawEmpty(int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (x == 0 || x == 2 || y == 0 || y == 2)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX + 1, actualY + 1, background);
                }
            }
        }
        board.SetPixel(2 + (offsetX) * 4 + 1, 2 + (offsetY) * 4, Color.Black);

    }
    void drawFeedback(int?[] array, int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {

                int actualX = x + (offsetX) * 4 + 1;
                int actualY = y + (offsetY) * 4;
                board.SetPixel(actualX + 1, actualY + 1, background);

            }
        }
        int index = 0;
        for (int y = 1; y <= 3; y += 2)
        {
            for (int x = 1; x <= 3; x += 2)
            {
                switch (array[index])
                {
                    case 0:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, line);
                        break;
                    case 1:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, Color.White);
                        break;
                    case 2:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, Color.Black);
                        break;
                    case null:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, line);
                        break;
                }

                index++;
            }
        }
    }
    void drawColor(Color color, int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + (offsetX) * 4 + 1;
                    int actualY = y + (offsetY) * 4;

                    board.SetPixel(actualX, actualY, line);

                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {

                int actualX = x + (offsetX) * 4 + 1;
                int actualY = y + (offsetY) * 4;
                board.SetPixel(actualX + 1, actualY + 1, color);

            }
        }


    }
    void drawFrame(int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + (offsetX) * 4 + 1;
                    int actualY = y + (offsetY) * 4;

                    board.SetPixel(actualX, actualY, frame);

                }
            }
        }
    }
    void drawBoard()
    {
        drawLine();
        drawIndicator(linepos);
        for (int x = 0; x < 4; x++)
        {
            drawCorrect(x, secret, x, 0, gameOver);
        }
        drawBlank(4, 0);
        drawBlank(5, 0);


        for (int i = 0; i < 11; i++)
        {
            int row = i + 1;

            for (int x = 0; x < 4; x++)
            {
                if (playerChoice[i][x] != null)
                {
                    drawColor(balls[playerChoice[i][x].Value], x, row);
                }
                else
                {
                    drawEmpty(x, row);
                }
            }
            drawFeedback(result[i], 4, row);
            drawColor(balls[i], 5, row);
        }

        drawFrame(5, vpos + 1);   
    }


    AnsiConsole.Live(board)
        .Start(ctx =>
        {
            drawBoard();
            ctx.Refresh();
            while (!gameOver)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;
                    switch (key)
                    {
                        case ConsoleKey.UpArrow:
                            vpos--;
                            if (vpos < 0)
                                vpos = 0;
                            break;

                        case ConsoleKey.DownArrow:
                            vpos++;
                            if (vpos > 10)
                                vpos = 10;
                            break;
                        case ConsoleKey.Spacebar:
                            playerChoice[linepos][hpos] = vpos;
                            if (hpos < 3)
                            {
                                hpos++;
                            }
                            break;
                        case ConsoleKey.Backspace:
                            playerChoice[linepos][hpos] = null;
                            if (hpos > 0)
                            {
                                hpos--;
                            }
                            break;
                        case ConsoleKey.Enter:
                            bool full = true;
                            for (int i = 0; i < 4; i++)
                            {
                                if (playerChoice[linepos][i] == null)
                                {
                                    full = false;
                                }
                            }
                            if (full)
                            {
                                result[linepos] = evaluate(playerChoice[linepos]);
                                won = true;
                                for (int i = 0; i < 4; i++)
                                {
                                    if (result[linepos][i] != 2)
                                    {
                                        won = false;
                                    }
                                }
                                if (won || linepos == 10)
                                {
                                    gameOver = true;
                                }
                                linepos++;
                                hpos = 0;
                                if (linepos > 10)
                                    linepos = 10;
                            }
                            break;
                    }

                    drawBoard();


                    ctx.Refresh();
                }
            }
        });

    if (won)
    {
        AnsiConsole.MarkupLine("[green]Nyertél![/]");
    }
    else
    {
        AnsiConsole.MarkupLine("[red]Vesztettél![/]");
    }

    gameHistories.Add(new GameHistory
    {
        PlayerChoice = playerChoice,
        Result = result,
        Secret = secret,
        Won = won
    });

    File.WriteAllBytes("history.dll", ceras.Serialize(gameHistories));

    Console.ReadKey();
}


Canvas matchRender(GameHistory history)
{
    Color background = new Color(133, 68, 68);
    Color line = new Color(165, 100, 100);

    Color[] balls = new Color[]
    {
        new Color(240, 240, 240), // fehér
        new Color(0, 0, 0),       // fekete
        new Color(240, 40, 40),   // piros
        new Color(50, 150, 60),   // zöld
        new Color(250, 235, 40),  // sárga
        new Color(35, 45, 200),   // kék
        new Color(85, 45, 10),    // barna
        new Color(150, 55, 155),  // lila
        new Color(250, 160, 165), // rózsaszín
        new Color(245, 145, 35),  // narancs
        new Color(150, 150, 150)  // szürke
    };

    Canvas board = new Canvas(30, 50); // width, height

    void drawLine()
    {
        for (int i = 0; i < 49; i++)
        {
            board.SetPixel(0, i, background);
        }
    }
    void drawBlank(int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                int actualX = x + offsetX * 4 + 1;
                int actualY = y + (offsetY) * 4;
                board.SetPixel(actualX, actualY, line);
            }
        }
    }
    void drawCorrect(int counter, int[] secret, int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (x == 0 || x == 2 || y == 0 || y == 2)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX + 1, actualY + 1, balls[secret[counter]]);
                }
            }
        }
        board.SetPixel(2 + (offsetX) * 4 + 1, 2 + (offsetY) * 4, balls[secret[counter]]);
    }
    void drawEmpty(int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (x == 0 || x == 2 || y == 0 || y == 2)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX + 1, actualY + 1, background);
                }
            }
        }
        board.SetPixel(2 + (offsetX) * 4 + 1, 2 + (offsetY) * 4, Color.Black);
    }
    void drawFeedback(int?[] array, int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + offsetX * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                int actualX = x + (offsetX) * 4 + 1;
                int actualY = y + (offsetY) * 4;
                board.SetPixel(actualX + 1, actualY + 1, background);
            }
        }
        int index = 0;
        for (int y = 1; y <= 3; y += 2)
        {
            for (int x = 1; x <= 3; x += 2)
            {
                switch (array[index])
                {
                    case 0:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, line);
                        break;
                    case 1:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, Color.White);
                        break;
                    case 2:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, Color.Black);
                        break;
                    case null:
                        board.SetPixel(x + offsetX * 4 + 1, y + offsetY * 4, line);
                        break;
                }

                index++;
            }
        }
    }
    void drawColor(Color color, int offsetX = 0, int offsetY = 0)
    {
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                if (x == 0 || x == 4 || y == 0 || y == 4)
                {
                    int actualX = x + (offsetX) * 4 + 1;
                    int actualY = y + (offsetY) * 4;
                    board.SetPixel(actualX, actualY, line);
                }
            }
        }
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                int actualX = x + (offsetX) * 4 + 1;
                int actualY = y + (offsetY) * 4;
                board.SetPixel(actualX + 1, actualY + 1, color);
            }
        }
    }
    void drawBoard()
    {
        drawLine();
        for (int x = 0; x < 4; x++)
        {
            drawCorrect(x, history.Secret, x, 0);
        }
        drawBlank(4, 0);
        drawBlank(5, 0);

        for (int i = 0; i < 11; i++)
        {
            int row = i + 1;

            for (int x = 0; x < 4; x++)
            {
                if (history.PlayerChoice[i][x] != null)
                {
                    drawColor(balls[history.PlayerChoice[i][x].Value], x, row);
                }
                else
                {
                    drawEmpty(x, row);
                }
            }
            drawFeedback(history.Result[i], 4, row);
            drawColor(balls[i], 5, row);
        }
    }

    drawBoard();
    return board;
}













async Task voicerec()
{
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
    float max = increment * 10;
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
    var shadow = FigletFont.Load("assets/Ansii-shadow.flf");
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







void generateFakeGames(int count)
{
    // Keep a copy of your existing history
    if (File.Exists("history.dll") && !File.Exists("history.backup.dll"))
        File.Copy("history.dll", "history.backup.dll");

    const int colorCount = 11;   // same as balls.Length in Mastermind()
    var random = new Random();
    int[] randomRow() => Enumerable.Range(0, 4)
        .Select(_ => random.Next(colorCount)).ToArray();

    // Same scoring as in Mastermind(): 2 = right place, 1 = right color
    int?[] score(int[] guess, int[] secret)
    {
        var feedback = new int?[4];
        var used = new bool[4];
        int index = 0;

        for (int i = 0; i < 4; i++)
            if (guess[i] == secret[i]) { feedback[index++] = 2; used[i] = true; }

        for (int i = 0; i < 4; i++)
        {
            if (guess[i] == secret[i]) continue;
            for (int j = 0; j < 4; j++)
                if (!used[j] && guess[i] == secret[j]) { feedback[index++] = 1; used[j] = true; break; }
        }
        return feedback;
    }

    gameHistories.Clear();

    for (int g = 0; g < count; g++)
    {
        int[] secret = randomRow();
        bool won = random.NextDouble() < 0.65;               // about 65% wins
        int turns = won ? random.Next(2, 12) : 11;           // a loss uses all 11 rows

        var guesses = new int?[11][];
        var results = new int?[11][];

        for (int row = 0; row < 11; row++)
        {
            guesses[row] = new int?[4];
            results[row] = new int?[4];
            if (row >= turns) continue;                      // unplayed row

            int[] guess;
            if (won && row == turns - 1)
                guess = (int[])secret.Clone();
            else
                do guess = randomRow(); while (guess.SequenceEqual(secret));

            guesses[row] = guess.Select(c => (int?)c).ToArray();
            results[row] = score(guess, secret);
        }

        gameHistories.Add(new GameHistory
        {
            PlayerChoice = guesses,
            Result = results,
            Secret = secret,
            Won = won,
            TimeStamp = DateTime.Now.AddMinutes(-random.Next(60 * 24 * 60))  // last 60 days
        });
    }

    gameHistories = gameHistories.OrderBy(h => h.TimeStamp).ToList();
    File.WriteAllBytes("history.dll", ceras.Serialize(gameHistories));

    // Check that the data survives saving and loading
    var loaded = ceras.Deserialize<List<GameHistory>>(File.ReadAllBytes("history.dll"));
    bool ok = loaded.Count == count &&
              loaded.Zip(gameHistories).All(p =>
                  p.First.Won == p.Second.Won &&
                  p.First.TimeStamp == p.Second.TimeStamp &&
                  p.First.Secret.SequenceEqual(p.Second.Secret) &&
                  p.First.PlayerChoice[0].SequenceEqual(p.Second.PlayerChoice[0]));

    Console.WriteLine(ok
        ? $"Saved {count} fake games, round-trip check OK."
        : "Round-trip check FAILED.");
    Console.ReadKey(true);
}


public class Soundtrack
{
    private WaveOut musicDevice;
    private AudioFileReader music;

    public void Play(string path, float volume = 0.4f)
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

class GameHistory
{
    public int?[][] PlayerChoice { get; set; }
    public int?[][] Result { get; set; }
    public int[] Secret { get; set; }
    public bool Won { get; set; }
    public DateTime TimeStamp { get; set; } = DateTime.Now;
}

