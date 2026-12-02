using Stack64.Assembler;
using Stack64.Core;
using Stack64.VM;
using Stack64.VM.IO;

namespace Stack64.Tests.Examples;

// SUMMARY:
// Plays the screen games with simple bots, one frame (sys 16) at a time, the way the web
// UI runs them: keys go in between frames, and the bot reads the game's state from memory.
// The golden tests only see a game with no keys; these check the parts that need playing.
public class GameExampleTests
{
    private const long StepsPerFrame = 1_000_000;

    // SUMMARY:
    // One running game: the machine, its input queue, and its label addresses.
    private class Game
    {
        public Machine Machine { get; }
        public QueuedSystemIO Io { get; }
        public Dictionary<string, ulong> Symbols { get; }
        public string Output { get; private set; } = "";

        public Game(string name)
        {
            string source = File.ReadAllText(Path.Combine(ExampleProgramTests.ExamplesFolder(), name + ".s"));
            AssemblyResult result = ProgramAssembler.Assemble(source);
            Assert.Empty(result.Diagnostics);
            Io = new QueuedSystemIO();
            Machine = new Machine(io: Io);
            Machine.LoadProgram(result.Binary);
            Symbols = result.Symbols;
        }

        // SUMMARY:
        // Runs until the next frame or the end, failing the test on a trap.
        public RunResult Frame()
        {
            RunResult result = Machine.Run(StepsPerFrame);
            Output += Io.TakeOutput();
            Assert.NotEqual(StopReason.Trapped, result.Reason);
            Assert.NotEqual(StopReason.StepLimit, result.Reason);
            return result;
        }

        // SUMMARY:
        // Reads an 8-byte field of the game's state block.
        public long State(int offset)
        {
            return (long)Machine.Memory.ReadUInt64(Symbols["state"] + (ulong)offset);
        }

        // SUMMARY:
        // Returns the color of the screen pixel at (x, y).
        public byte Pixel(int x, int y)
        {
            return Machine.Screen.GetPixel(x, y);
        }
    }

    // SUMMARY:
    // Checks that the pong computer never misses: with no player input it wins 5-0, and
    // its paddle covers the ball every time the ball reaches its paddle.
    [Fact]
    public void Pong_ComputerNeverMisses()
    {
        Game game = new Game("pong");
        int hits = 0;
        while (game.Frame().Reason == StopReason.Yielded)
        {
            bool justHit = game.State(0) == MachineConstants.DefaultScreenWidth - 8 && game.State(16) < 0;
            if (justHit)
            {
                hits++;
                Assert.InRange(game.State(8) - game.State(40), -1, 15);
            }
        }

        Assert.Equal(0, game.State(48));
        Assert.Equal(5, game.State(56));
        Assert.EndsWith("Computer wins!\n", game.Output);
        Assert.True(hits >= 5);
    }

    // SUMMARY:
    // Checks snake with a bot that steers toward the food without turning back, leaving
    // the grid, or running into itself: it should eat 10 times and grow to 13 segments.
    [Fact]
    public void Snake_BotEatsAndGrows()
    {
        Game game = new Game("snake");
        int width = MachineConstants.DefaultScreenWidth / 4;
        int height = MachineConstants.DefaultScreenHeight / 4;

        for (int frame = 0; frame < 20_000 && game.State(48) < 10; frame++)
        {
            Assert.Equal(StopReason.Yielded, game.Frame().Reason);
            game.Io.AddInput(SnakeBotKey(game, width, height));
        }

        Assert.Equal(10, game.State(48));
        Assert.Equal(13, game.State(8));
        Assert.Equal(0xE0, game.Pixel((int)game.State(32) * 4, (int)game.State(40) * 4));
    }

    // SUMMARY:
    // Picks the snake bot's next key: the first safe move from a list that prefers going
    // toward the food.
    private static string SnakeBotKey(Game game, int width, int height)
    {
        ulong headAddress = game.Symbols["body"] + (ulong)(game.State(0) * 2);
        int x = game.Machine.Memory.ReadUInt8(headAddress);
        int y = game.Machine.Memory.ReadUInt8(headAddress + 1);
        long foodX = game.State(32);
        long foodY = game.State(40);
        long dirX = game.State(16);
        long dirY = game.State(24);

        List<(string Key, int Dx, int Dy)> moves = new List<(string, int, int)>();
        if (foodX > x) moves.Add(("d", 1, 0));
        if (foodX < x) moves.Add(("a", -1, 0));
        if (foodY > y) moves.Add(("s", 0, 1));
        if (foodY < y) moves.Add(("w", 0, -1));
        moves.Add(("d", 1, 0));
        moves.Add(("s", 0, 1));
        moves.Add(("a", -1, 0));
        moves.Add(("w", 0, -1));

        foreach ((string key, int dx, int dy) in moves)
        {
            bool reverses = dx == -dirX && dy == -dirY;
            int nx = x + dx;
            int ny = y + dy;
            bool onGrid = nx >= 0 && ny >= 0 && nx < width && ny < height;
            if (reverses || !onGrid)
            {
                continue;
            }
            ulong cell = game.Symbols["grid"] + (ulong)(ny * width + nx);
            if (game.Machine.Memory.ReadUInt8(cell) == 0)
            {
                return key;
            }
        }
        return "";
    }

    // SUMMARY:
    // Checks bricks with a bot that keeps the paddle under the ball (and sometimes off
    // center, to change the angle): it should break all 40 bricks without losing a life.
    [Fact]
    public void Bricks_BotBreaksEveryBrick()
    {
        Game game = new Game("bricks");
        int frame = 0;
        while (game.Frame().Reason == StopReason.Yielded && frame < 50_000)
        {
            frame++;
            long ballX = game.State(0);
            long paddleX = game.State(32);
            long target = ballX - ((frame / 600) % 2 == 0 ? 9 : 4);
            if (paddleX < target - 1)
            {
                game.Io.AddInput("d");
            }
            else if (paddleX > target + 1)
            {
                game.Io.AddInput("a");
            }
        }

        Assert.True(game.Machine.IsHalted);
        Assert.Equal("You win! Score: 40\n", game.Output);
        Assert.Equal(3, game.State(40));
    }

    // SUMMARY:
    // Checks paint the way the web UI sends keys (held keys once per frame): holding
    // space and D draws white, 2 switches to red, and 8 draws black (erases). The cursor
    // covers one pixel until q puts it back.
    [Fact]
    public void Paint_DrawsWhileSpaceIsHeld()
    {
        Game game = new Game("paint");
        game.Frame();
        int x = (int)game.State(0);
        int y = (int)game.State(8);

        foreach (string keys in new[] { " d", " d", " d", "2", " d", " d", "8", " a", "d" })
        {
            game.Io.AddInput(keys);
            game.Frame();
        }

        Assert.Equal(0xFF, game.Pixel(x, y));
        Assert.Equal(0xFF, game.Pixel(x + 2, y));
        Assert.Equal(0xE0, game.Pixel(x + 3, y));
        Assert.Equal(0x00, game.Pixel(x + 4, y));
        Assert.Equal(0x00, game.Pixel(x + 6, y));

        game.Io.AddInput("q");
        Assert.Equal(StopReason.Halted, game.Frame().Reason);
        Assert.Equal(0x00, game.Pixel(x + 5, y));
        Assert.EndsWith("Bye!\n", game.Output);
    }
}
