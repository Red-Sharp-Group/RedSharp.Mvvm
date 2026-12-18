# Red Sharp MVVM Packages

<img src="Assets/Advertisement.png" width="275" align="left"/>

Look, it is a simple, plain solution. I am not trying to hide something under `private` or `internal` without an absolute need, it doesn't contain auto-generators, that make code behind curtains (at least for now), or any other fancy stuff, it probably has analogs and maybe they even better.

If you like to use the packages or source code, [you are welcome to do it](LICENSE). If my code helps someones to solve their tasks - it was all worth it.

<br/><br/><br/><br/><br/><br/><br/>

> Yes, it is a unicorn. With a rainbow horn. On an MVVM library.
> I know, it says nothing about view-models, commands or collections. I had no idea what an MVVM library icon is supposed to look like, and the unicorn came out great, so it stays. Every package here wears it.

## General MVVM library

<img src="Source/RedSharp.Mvvm/PackageIcon.png" width="100" align="left"/>

**RedSharp.Mvvm package**

The base of everything else here. You write a property, you raise an event, no magic in between.

- `ObservableObject` - `INotifyPropertyChanging` and `INotifyPropertyChanged` with compare-and-set helpers, separate ones for strings and floating-point numbers.
- Commands - regular, async, cancellable and with progress reporting, with or without a parameter.
- Async commands don't run twice at the same time, don't make the UI blink on short operations and don't crash the application on exceptions.

[Full description](Source/RedSharp.Mvvm/PackageReadme.md)

>The package is available for `.Net Framework`, `.Net Standard` and `.Net Core`.

## MVVM Components library

<img src="Source/RedSharp.Mvvm.Components/PackageIcon.png" width="100" align="left"/>

**RedSharp.Mvvm.Components package**

Inheritance gives you one parent, components give you as many helpers as you need. A view-model owns its components, the components hear when its properties change.

- `CompositeObservableObject` - the owner, attach components to it.
- Change tracking (`IChangeTracking`) - `IsChanged` turns on when a tracked property changes.
- Edit with cancel (`IEditableObject`) - `BeginEdit` makes a backup, `CancelEdit` puts it back.
- Ready-made base classes with one of them already attached, if one is all you need.

[Full description](Source/RedSharp.Mvvm.Components/PackageReadme.md)

>The package is available for `.Net Framework`, `.Net Standard` and `.Net Core`.

## Observable collections library

<img src="Source/RedSharp.Mvvm.Collections/PackageIcon.png" width="100" align="left"/>

**RedSharp.Mvvm.Collections package**

What `ObservableCollection<T>` should have been. Wrappers around the collections you already have, ready for WPF and Avalonia.

- List, collection, set and dictionary, each with its own interface and a read-only version of it.
- Range operations - `AddRange`, `InsertRange`, `RemoveRange`, with a choice of how ranges are notified.
- Dictionary `Keys` and `Values` are observable too.
- Property changes of the items are re-raised by the collection, so you don't have to subscribe to every item yourself.

[Full description](Source/RedSharp.Mvvm.Collections/PackageReadme.md)

>The package is available for `.Net Framework`, `.Net Standard` and `.Net Core`.

## MVVM Bindings library

<img src="Source/RedSharp.Mvvm.Bindings/PackageIcon.png" width="100" align="left"/>

**RedSharp.Mvvm.Bindings package**

Bindings the way WPF does them, but in code and without a UI framework.

- Property paths - `customer.Bind(x => x.Address).Bind(x => x.City)` follows every step of the path.
- Converters - `Convert(...)` transforms the value on the way.
- Two-way updates - write into the binding, the value goes back into the model.
- Use a binding as a standalone observable expression, or attach it to a view-model as its own property.

[Full description](Source/RedSharp.Mvvm.Bindings/PackageReadme.md)

>The package is available for `.Net Framework`, `.Net Standard` and `.Net Core`.
