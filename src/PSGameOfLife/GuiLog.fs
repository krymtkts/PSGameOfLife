namespace PSGameOfLife

open System.Diagnostics

[<AbstractClass; Sealed>]
type internal GuiLog =
#if DEBUG || SHOW_FPS
    static member WriteLine(message: string) = stdout.WriteLine message
#else
    [<Conditional("SHOW_FPS")>]
    static member WriteLine(_message: string) = ()
#endif
