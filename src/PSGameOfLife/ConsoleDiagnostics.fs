namespace PSGameOfLife

open System.Diagnostics

#if DEBUG || SHOW_FPS
open PSGameOfLife.Diagnostics
#endif

[<AbstractClass; Sealed>]
type internal ConsoleDiagnostics =
    [<Conditional("DEBUG")>]
#if DEBUG
    static member AppendPosition(header: byref<string>, position: int * int, diff: int) =
        header <- $"%s{header} Position: %A{position} Diff: %d{diff}"
#else
    static member AppendPosition(_header: byref<string>, _position: int * int, _diff: int) = ()
#endif

#if DEBUG || SHOW_FPS
    static member AppendFps(header: byref<string>) =
        header <- $"%s{header} FPS: %.2f{FpsCounter.get ()}"
#else
    [<Conditional("SHOW_FPS")>]
    static member AppendFps(_header: byref<string>) = ()
#endif
