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
        // NOTE: FSharp.Compiler.Service can report FS0001 when the tuple hole also uses %A.
        header <- $"%s{header} Position: {position} Diff: %d{diff}"
#else
    static member AppendPosition(_header: byref<string>, _position: int * int, _diff: int) = ()
#endif

#if DEBUG || SHOW_FPS
    static member AppendFps(header: byref<string>) =
        // NOTE: FSharp.Compiler.Service can report FS0001 when the header hole also uses %s.
        header <- $"{header} FPS: %.2f{FpsCounter.get ()}"
#else
    [<Conditional("SHOW_FPS")>]
    static member AppendFps(_header: byref<string>) = ()
#endif
