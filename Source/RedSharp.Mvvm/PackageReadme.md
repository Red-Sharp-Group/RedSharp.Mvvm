# RedSharp.Mvvm

Base classes for MVVM. Observable object. Commands. That's it.

No source generators. No code hiding behind curtains (at least yet). You write a property, you raise an event. Like a grown-up.

Works on `.NET Framework 4.8`, `.NET Standard 2.0` and `.NET 8`. WPF, Avalonia, whatever. If it understands `ICommand` and `INotifyPropertyChanged`, it'll do.

## What's in the box

| Type | What it does |
|---|---|
| `ObservableObject` | Raises `PropertyChanging` and `PropertyChanged`. Compares before it sets. |
| `Command`, `Command<T>` | Runs a delegate. |
| `AsyncCommand`, `AsyncCommand<T>` | Runs a `Task`. Won't run twice at the same time. |
| `AsyncCancellableCommand`, `AsyncCancellableCommand<T>` | Same, plus a `CancelCommand`. |
| `ProgressCommand`, `ProgressCommand<T>` | Runs a `Task`, reports `Progress` from 0.0 to 1.0. |
| `ProgressCancellableCommand`, `ProgressCancellableCommand<T>` | Progress and cancellation. The whole breakfast. |

## Observable object

```csharp
public class PersonViewModel : ObservableObject
{
    private string _name;

    public string Name
    {
        get => _name;
        set => CompareAndSetValue(ref _name, value);
    }
}
```

The event fires only when the value actually changes. Strings and floating-point numbers have their own `CompareAndSet...` methods, because `0.1 + 0.2` is not `0.3` and never will be.

## Commands

```csharp
SaveCommand = new Command(Save, () => IsDirty);

LoadCommand = new AsyncCommand(LoadAsync);

DownloadCommand = new ProgressCancellableCommand(async (progress, token) =>
{
    for (var i = 0; i <= 100; i++)
    {
        token.ThrowIfCancellationRequested();

        await Task.Delay(50, token);

        progress.Report(i / 100.0);
    }
});
```

```xml
<Button Content="Download" Command="{Binding DownloadCommand}" />
<Button Content="Stop" Command="{Binding DownloadCommand.CancelCommand}" />
<ProgressBar Maximum="1" Value="{Binding DownloadCommand.Progress}" />
```

Things you should know:

- **Exceptions don't crash your app.** They go to `Trace`. Handle your own errors inside the delegate if you care about them. You should.
- **Async commands don't run twice.** `CanExecute` returns `false` while the command is busy.
- **`IsRunning` waits 50 ms before turning on.** Short operations don't make your spinner blink. Nobody likes a blinking spinner.
- **Cancellation is not an error.** An `OperationCanceledException` from the user's cancel request is swallowed quietly.
- **Wrong parameter type is ignored.** The command just doesn't execute and writes a line to `Trace`.
- **Call `RaiseCanExecute()`** when the condition in your predicate changes. The command can't read your mind.

## Related packages

- `RedSharp.Mvvm.Bindings` — bindings, the way WPF does them.
- `RedSharp.Mvvm.Collections` — observable collections.

Source, issues and the rest: https://github.com/Red-Sharp-Group/RedSharp.Mvvm
