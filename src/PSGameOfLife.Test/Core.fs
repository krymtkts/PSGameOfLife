module PSGameOfLife.Tests.Core

open System
open System.Threading
open System.Threading.Tasks

open Avalonia
open Avalonia.Headless
open Avalonia.Input
open Avalonia.Interactivity
open Avalonia.Threading
open Expecto
open Expecto.Flip

open PSGameOfLife.Core
open PSGameOfLife.View.Avalonia
open System.Collections.Concurrent

type HeadlessAppBuilder =
    static member BuildAvaloniaApp() =
        let options = AvaloniaHeadlessPlatformOptions()
        options.UseHeadlessDrawing <- false

        AppBuilder.Configure<App>().UseSkia().UseHeadless(options)

let private headlessBoard =
    {
        Column = 1<col>
        Row = 1<row>
        Lives = 0
        Generation = 0
        Interval = 1<ms>
        Cells = array2D [| [| Dead |] |]
    }

let private startHeadlessSession () =
    HeadlessUnitTestSession.StartNew(typeof<HeadlessAppBuilder>, AvaloniaTestIsolationLevel.PerTest)

let private dispatch (session: HeadlessUnitTestSession) (action: unit -> 'T) =
    session.Dispatch(Func<'T>(action), CancellationToken.None).GetAwaiter().GetResult()

let private dispatchAsync (session: HeadlessUnitTestSession) (action: unit -> Task<'T>) =
    session.Dispatch<'T>(Func<Task<'T>>(action), CancellationToken.None).GetAwaiter().GetResult()

let private runPendingJobs () =
    Dispatcher.UIThread.RunJobs(Nullable<DispatcherPriority>(DispatcherPriority.Input))

let private headlessTest name body =
    test name {
        use session = startHeadlessSession ()
        body session
    }

[<Tests>]
let testsCore =
    testList
        "Core"
        [

            test "When a dead cell without neighbors" {
                let origin =
                    {
                        Column = 1<col>
                        Row = 1<row>
                        Lives = 0
                        Generation = 0
                        Interval = 0<ms>
                        Cells = array2D [| [| Dead |] |]
                    }

                let partitioner = Partitioner.Create(0, int origin.Row)
                let mutable board = origin
                let mutable buffer = Array2D.copy board.Cells

                nextGeneration partitioner &buffer &board

                board
                |> Expect.equal
                    "should stay dead"
                    { origin with
                        Generation = 1
                        Cells = array2D [| [| Dead |] |]
                    }
            }

            test "When a live cell without neighbors" {
                let origin =
                    {
                        Column = 1<col>
                        Row = 1<row>
                        Lives = 1
                        Generation = 0
                        Interval = 0<ms>
                        Cells = array2D [| [| Live |] |]
                    }

                let partitioner = Partitioner.Create(0, int origin.Row)
                let mutable board = origin
                let mutable buffer = Array2D.copy board.Cells

                nextGeneration partitioner &buffer &board

                board
                |> Expect.equal
                    "should die"
                    { board with
                        Lives = 0
                        Generation = 1
                        Cells = array2D [| [| Dead |] |]
                    }
            }

            test "When 3 live neighbors in a 2x2 board" {
                let origin =
                    {
                        Column = 2<col>
                        Row = 2<row>
                        Lives = 3
                        Generation = 0
                        Interval = 0<ms>
                        Cells =
                            array2D
                                [|

                                    [| Dead; Live |]
                                    [| Live; Live |]

                                |]
                    }

                let partitioner = Partitioner.Create(0, int origin.Row)
                let mutable board = origin
                let mutable buffer = Array2D.copy board.Cells

                nextGeneration partitioner &buffer &board

                board
                |> Expect.equal
                    "should become Block"
                    { board with
                        Lives = 4
                        Generation = 1
                        Cells =
                            array2D
                                [|

                                    [| Live; Live |]
                                    [| Live; Live |]

                                |]
                    }
            }

            test "When Block" {
                let origin =
                    {
                        Column = 2<col>
                        Row = 2<row>
                        Lives = 4
                        Generation = 0
                        Interval = 0<ms>
                        Cells =
                            array2D
                                [|

                                    [| Live; Live |]
                                    [| Live; Live |]

                                |]
                    }

                let partitioner = Partitioner.Create(0, int origin.Row)
                let mutable board = origin
                let mutable buffer = Array2D.copy board.Cells

                nextGeneration partitioner &buffer &board

                board
                |> Expect.equal
                    "should stay alive"
                    { board with
                        Generation = 1
                        Cells =
                            array2D
                                [|

                                    [| Live; Live |]
                                    [| Live; Live |]

                                |]
                    }
            }


            test "when Blinker is vertical" {
                let origin =
                    {
                        Column = 3<col>
                        Row = 3<row>
                        Lives = 3
                        Generation = 0
                        Interval = 0<ms>
                        Cells =
                            array2D
                                [|

                                    [| Dead; Live; Dead |]
                                    [| Dead; Live; Dead |]
                                    [| Dead; Live; Dead |]

                                |]
                    }

                let partitioner = Partitioner.Create(0, int origin.Row)
                let mutable board = origin
                let mutable buffer = Array2D.copy board.Cells

                nextGeneration partitioner &buffer &board

                board
                |> Expect.equal
                    "should become a horizontal line"
                    { board with
                        Generation = 1
                        Cells =
                            array2D
                                [|

                                    [| Dead; Dead; Dead |]
                                    [| Live; Live; Live |]
                                    [| Dead; Dead; Dead |]

                                |]
                    }
            }

        ]

[<Tests>]
let testsContext =
    testSequenced (
        testList
            "Host context"
            [
                testCase "GUI scope restores null and existing contexts on success and failure" (fun () ->
                    let original = SynchronizationContext.Current

                    try
                        for context in ([ null; SynchronizationContext() ]: (SynchronizationContext | null) list) do
                            for fails in [ false; true ] do
                                SynchronizationContext.SetSynchronizationContext(context)
                                let error = InvalidOperationException("probe")

                                try
                                    withHostContext (fun () ->
                                        SynchronizationContext.SetSynchronizationContext(SynchronizationContext())

                                        if fails then
                                            raise error)

                                    if fails then
                                        failtest "expected the original exception"
                                with :? InvalidOperationException as actual ->
                                    Expect.isTrue
                                        "exception identity is preserved"
                                        (obj.ReferenceEquals(error, actual))

                                Expect.isTrue
                                    "host context is restored"
                                    (obj.ReferenceEquals(context, SynchronizationContext.Current))
                    finally
                        SynchronizationContext.SetSynchronizationContext(original))

                testCase "console loop advances without pumping the caller context" (fun () ->
                    use posted = new ManualResetEventSlim(false)
                    use finished = new ManualResetEventSlim(false)
                    let queue = ConcurrentQueue<SendOrPostCallback * (obj | null)>()

                    let context =
                        { new SynchronizationContext() with
                            override _.Post(callback, state) =
                                queue.Enqueue((callback, state))
                                posted.Set()
                        }

                    let mutable frames = 0
                    let mutable generation = -1
                    let mutable failure: exn option = None

                    let worker =
                        Thread(
                            ThreadStart(fun () ->
                                SynchronizationContext.SetSynchronizationContext(context)

                                try
                                    PSGameOfLife.View.Character.runLoop
                                        (fun board ->
                                            frames <- frames + 1
                                            generation <- board.Generation)
                                        (fun () -> frames >= 2)
                                        headlessBoard
                                with ex ->
                                    failure <- Some ex

                                finished.Set())
                        )

                    worker.IsBackground <- true
                    worker.Start()
                    let completed = finished.Wait(TimeSpan.FromSeconds(2.0))

                    if not completed then
                        let deadline = DateTime.UtcNow.AddSeconds(2.0)

                        while not finished.IsSet && DateTime.UtcNow < deadline do
                            let mutable item = Unchecked.defaultof<SendOrPostCallback * (obj | null)>

                            if queue.TryDequeue(&item) then
                                let callback, state = item
                                callback.Invoke(state)
                            else
                                posted.Wait(10) |> ignore
                                posted.Reset()

                    Expect.isTrue "worker is cleaned up" (worker.Join(1000))
                    Expect.isTrue "loop finishes without a context pump" completed
                    Expect.equal "two frames are rendered" 2 frames
                    Expect.equal "generation advances" 1 generation
                    Expect.equal "loop succeeds" None failure)
            ]
    )

[<Tests>]
let testsAvalonia =
    testSequenced (
        testList
            "Avalonia"
            [

                headlessTest "GUI scope restores context after headless window close" (fun session ->
                    dispatch session (fun () ->
                        let original = SynchronizationContext.Current

                        try
                            SynchronizationContext.SetSynchronizationContext(null)

                            withHostContext (fun () ->
                                SynchronizationContext.SetSynchronizationContext(original)
                                use cts = new CancellationTokenSource()
                                let window = new MainWindow(1, headlessBoard, cts, fun () -> ())
                                window.Show()
                                window.Close()
                                Expect.isTrue "close cancels the loop token" cts.IsCancellationRequested)

                            Expect.isTrue
                                "host context is null after GUI scope"
                                (isNull SynchronizationContext.Current)
                        finally
                            SynchronizationContext.SetSynchronizationContext(original)))

                headlessTest "window close raises Closed and cancels the token" (fun session ->
                    let closed, cancelled =
                        dispatch session (fun () ->
                            let mutable closed = false
                            use cts = new CancellationTokenSource()
                            let window = new MainWindow(1, headlessBoard, cts, fun () -> ())

                            window.Closed.Add(fun _ -> closed <- true)
                            window.Show()
                            window.Close()

                            closed, cts.IsCancellationRequested)

                    Expect.isTrue "window close should raise Closed" closed
                    Expect.isTrue "window close should cancel the token" cancelled)

                headlessTest "Q requests shutdown once and handles the key" (fun session ->
                    let closedBeforeJobs, requests, handled =
                        dispatch session (fun () ->
                            let mutable requests = 0
                            let mutable closed = false
                            let mutable handled = false
                            use cts = new CancellationTokenSource()

                            let window =
                                new MainWindow(1, headlessBoard, cts, fun () -> requests <- requests + 1)

                            window.Closed.Add(fun _ -> closed <- true)

                            window.AddHandler(
                                InputElement.KeyDownEvent,
                                EventHandler<KeyEventArgs>(fun _ e -> handled <- e.Handled),
                                RoutingStrategies.Bubble,
                                true
                            )

                            window.Show()
                            window.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.None)
                            let closedBeforeJobs = closed
                            runPendingJobs ()
                            window.Close()
                            closedBeforeJobs, requests, handled)

                    Expect.isFalse "Q should not close the window during key handling" closedBeforeJobs
                    Expect.equal "Q should request shutdown once" 1 requests
                    Expect.isTrue "Q should be handled" handled)

                headlessTest "Q shutdown callback can close the window" (fun session ->
                    let requests, closed, cancelled =
                        dispatch session (fun () ->
                            let mutable requests = 0
                            let mutable closed = false
                            let mutable closeWindow = fun () -> ()
                            use cts = new CancellationTokenSource()

                            let window =
                                new MainWindow(
                                    1,
                                    headlessBoard,
                                    cts,
                                    fun () ->
                                        requests <- requests + 1
                                        closeWindow ()
                                )

                            closeWindow <- window.Close
                            window.Closed.Add(fun _ -> closed <- true)
                            window.Show()
                            window.KeyPressQwerty(PhysicalKey.Q, RawInputModifiers.None)
                            runPendingJobs ()

                            let closedByQ = closed

                            if not closed then
                                window.Close()

                            requests, closedByQ, cts.IsCancellationRequested)

                    Expect.equal "Q should invoke the shutdown callback once" 1 requests
                    Expect.isTrue "Q shutdown should close the window" closed
                    Expect.isTrue "Q shutdown should cancel the token" cancelled)

                headlessTest "FPS overlay follows the build configuration" (fun session ->
                    let overlayTexts =
                        dispatchAsync session (fun () ->
                            task {
                                use cts = new CancellationTokenSource()
                                let window = new MainWindow(1, headlessBoard, cts, fun () -> ())
                                let keepAlive = new Avalonia.Controls.Window()
                                keepAlive.Show()
                                window.Show()
                                let loopTask = window.StartLoop()

                                let texts =
                                    try
                                        runPendingJobs ()

                                        let stack =
                                            match window.Content with
                                            | :? Controls.StackPanel as stack -> stack
                                            | _ -> failtest "expected the game layout"

                                        stack.Children
                                        |> Seq.choose (function
                                            | :? Controls.Canvas as canvas -> Some canvas.Children
                                            | _ -> None)
                                        |> Seq.collect id
                                        |> Seq.choose (function
                                            | :? Controls.TextBlock as label -> Some label.Text
                                            | _ -> None)
                                        |> Seq.toList
                                    finally
                                        window.Close()

                                try
                                    do! loopTask
                                    return texts
                                finally
                                    keepAlive.Close()
                            })

#if DEBUG || SHOW_FPS
                    match overlayTexts with
                    | [ text ] ->
                        let text = text |> Option.ofObj |> Option.defaultValue ""
                        Expect.isTrue "overlay should display FPS" (text.StartsWith("FPS: ", StringComparison.Ordinal))
                    | _ -> failtest "expected one FPS overlay"
#else
                    Expect.isEmpty "normal Release should have no overlay label" overlayTexts
#endif
                )

                headlessTest "game loop task completes after window close" (fun session ->
                    let cancelled =
                        dispatchAsync session (fun () ->
                            task {
                                use cts = new CancellationTokenSource()
                                let window = new MainWindow(1, headlessBoard, cts, fun () -> ())
                                let keepAlive = new Avalonia.Controls.Window()
                                window.Show()
                                keepAlive.Show()
                                let loopTask: Task = window.StartLoop()
                                window.Close()
                                do! loopTask
                                keepAlive.Close()
                                return cts.IsCancellationRequested
                            })

                    Expect.isTrue "window close should cancel the game loop" cancelled)

            ]
    )
