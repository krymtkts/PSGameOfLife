module PSGameOfLife.View.Character

open System
open System.Globalization
open System.Text

open PSGameOfLife.Core
open PSGameOfLife
#nowarn "9"

open System.Collections.Concurrent
open System.Threading.Tasks

type Screen() =
    [<Literal>]
    let heightOfHeader = 3

    // NOTE: this is a hack to render at the same position without causing scrolling.
    [<Literal>]
    let heightForAdjustment = 2

    let startY = Console.GetCursorPosition().ToTuple() |> snd
    let width = LanguagePrimitives.Int32WithMeasure<col> Console.WindowWidth

    let height =
        Console.WindowHeight - heightOfHeader - heightForAdjustment
        |> LanguagePrimitives.Int32WithMeasure<row>

    let originalOut = Console.Out

    let writer =
        let sw = new IO.StreamWriter(Console.OpenStandardOutput(), Console.OutputEncoding)

        sw.AutoFlush <- false
        sw |> Console.SetOut
        sw

    let screenHeight = int height + heightOfHeader

    let diff, remaining =
        let remaining = Console.WindowHeight - startY

        // NOTE: 1 is a hack to render at the same position without causing scrolling.
        screenHeight - remaining + 1
        |> function
            | diff when diff > 0 -> diff, remaining
            | _ -> 0, 0

    do
        Console.CursorVisible <- false
        // NOTE: add lines to the end of the screen for scrolling using the PSReadLine method.
        String.replicate (diff + remaining) Environment.NewLine |> Console.Write

        writer.Flush()
        // NOTE: 1 is a hack to render at the same position without causing scrolling.
        (0, startY - (if diff = 0 then 0 else diff + 1)) |> Console.SetCursorPosition

    interface IDisposable with
        member __.Dispose() =
            let pos = Console.GetCursorPosition().ToTuple()

            String.replicate Console.WindowWidth " "
            |> Array.replicate screenHeight
            |> Array.iter Console.WriteLine

            writer.Flush()
            pos |> Console.SetCursorPosition

            Console.SetOut originalOut
            writer.Dispose()

            // NOTE: get_CursorPosition doesn't work on Linux, so we cannot backup the cursor position. We can only set it back to true directly.
            Console.CursorVisible <- true

    member inline __.Write(s: string) = s |> Console.Write
    member inline __.WriteLine(s: string) = s |> Console.WriteLine
    member inline __.WriteLineCharArray(s: char array) = s |> Console.WriteLine
    member inline __.EmptyWriteLine() = Console.WriteLine()
    member __.Flush() = writer.Flush()
    member inline __.GetCursorPosition() = Console.GetCursorPosition().ToTuple()
    member inline __.SetCursorPosition(x: int, y: int) = (x, y) |> Console.SetCursorPosition
    member inline __.KeyAvailable() = Console.KeyAvailable
    member inline __.ReadKey() = Console.ReadKey(true)

    member __.Column = width
    member __.Row = height
    member __.Diff = diff

let inline toSymbol cell =
    match cell with
    | Dead -> ' '
    | Live -> 'X'

type Renderer(screen: Screen) =
    // NOTE: FSharp.Compiler.Service can report FS0001 for the two aligned interpolation holes.
    static let statusFormat = CompositeFormat.Parse("#Generation: {0,10} Living: {1,10}")

    let partitioner = Partitioner.Create(0, int screen.Row)

    let lineBuffers =
        Array.init (int screen.Row) (fun _ -> Array.create (int screen.Column) ' ')

    member __.Render(board: Board) =
        let pos = screen.GetCursorPosition()
        let mutable info = $"#Press Q to quit. Board: %d{board.Column} x %d{board.Row}"
        ConsoleDiagnostics.AppendPosition(&info, pos, screen.Diff)
        ConsoleDiagnostics.AppendFps(&info)
        info |> screen.WriteLine

        String.Format<int, int>(CultureInfo.InvariantCulture, statusFormat, board.Generation, board.Lives)
        |> screen.WriteLine

        screen.EmptyWriteLine()

        Parallel.ForEach(
            partitioner,
            fun (startIdx, endIdx) ->
                for y in startIdx .. endIdx - 1 do
                    for x in 0 .. int board.Column - 1 do
                        lineBuffers[y][x] <- toSymbol board.Cells.[y, x]
        )
        |> ignore

        lineBuffers |> Array.iter screen.WriteLineCharArray
        screen.Flush()
        pos |> screen.SetCursorPosition

let inline stopRequested<'Screen
    when 'Screen: (member KeyAvailable: unit -> bool) and 'Screen: (member ReadKey: unit -> ConsoleKeyInfo)>
    (screen: 'Screen)
    =
    if screen.KeyAvailable() then
        let key = screen.ReadKey()
        if key.Key = ConsoleKey.Q then true else false
    else
        false

[<Literal>]
let defaultInterval = 100<ms>

let runLoop (render: Board -> unit) (stop: unit -> bool) (board: Board) =
    task {
        let mutable b = board
        let partitioner = Partitioner.Create(0, int board.Row)
        let mutable buffer = Array2D.copy b.Cells

        while not <| stop () do
            render b
            do! Task.Delay(int board.Interval) |> _.ConfigureAwait(false)
            nextGeneration partitioner &buffer &b
    }
    |> Task.WaitAll

let inline game (screen: ^Screen) (board: Board) =
    let renderer = new Renderer(screen)
    runLoop renderer.Render (fun () -> stopRequested screen) board
