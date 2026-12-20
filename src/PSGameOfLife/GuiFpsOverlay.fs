module internal PSGameOfLife.GuiFpsOverlay

open Avalonia.Controls
open System.Diagnostics

#if DEBUG || SHOW_FPS
open Avalonia.Media
open PSGameOfLife.Diagnostics
#endif

[<AbstractClass; Sealed>]
type Overlay =
#if DEBUG || SHOW_FPS
    static member Attach(canvas: Canvas) =
        let label =
            TextBlock(Foreground = Brushes.Yellow, Background = SolidColorBrush(Color.Parse("#80000000")))

        Canvas.SetTop(label, 0.0)
        Canvas.SetRight(label, 0.0)
        label.SetValue(Canvas.ZIndexProperty, 100) |> ignore
        canvas.Children.Add label

    static member Update(canvas: Canvas) =
        match canvas.Children[canvas.Children.Count - 1] with
        | :? TextBlock as label -> label.Text <- $"FPS: %.2f{FpsCounter.get ()}"
        | _ -> ()
#else
    [<Conditional("SHOW_FPS")>]
    static member Attach(_canvas: Canvas) = ()

    [<Conditional("SHOW_FPS")>]
    static member Update(_canvas: Canvas) = ()
#endif
