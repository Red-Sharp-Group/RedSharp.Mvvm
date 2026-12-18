# RedSharp.Mvvm.Components

Components for your view-models. Change tracking. Edit and cancel. Attach what you need, skip what you don't.

Inheritance gives you one parent. Components give you as many helpers as you want, and none of them asks for your base class. A view-model owns its components, the components hear when its properties change.

Works on `.NET Framework 4.8`, `.NET Standard 2.0` and `.NET 8`.

## What's in the box

| Type | What it does |
|---|---|
| `CompositeObservableObject` | An `ObservableObject` that holds components and tells them about property changes. |
| `ChangeTrackingComponent` | `IChangeTracking`. `IsChanged` turns `true` when a tracked property changes. |
| `EditableObjectComponent` | `IEditableObject`. `BeginEdit` makes a backup, `CancelEdit` puts it back. |
| `ChangeTrackingObservableObject` | Base class with change tracking already attached. |
| `EditableObservableObject` | Base class with edit and cancel already attached. |

## Change tracking

```csharp
public class PersonViewModel : ChangeTrackingObservableObject
{
    static PersonViewModel() => TrackAllProperties<PersonViewModel>();

    private string _name;

    public string Name
    {
        get => _name;
        set => CompareAndSetValue(ref _name, value);
    }
}

person.Name = "Ron";      // person.IsChanged == true
person.AcceptChanges();   // person.IsChanged == false
```

## Edit and cancel

```csharp
public class PersonViewModel : EditableObservableObject
{
    static PersonViewModel() => BackupProperties<PersonViewModel>(nameof(Name));

    // ... same Name property
}

person.BeginEdit();
person.Name = "Tammy";
person.CancelEdit();      // Name is back. As it should be.
```

## Both at once, or your own

Need both? Take `CompositeObservableObject` and attach them yourself.

```csharp
public class PersonViewModel : CompositeObservableObject
{
    private readonly ChangeTrackingComponent _tracking;

    public PersonViewModel()
    {
        _tracking = new ChangeTrackingComponent(this);

        AttachInternalComponent(_tracking);
        AttachInternalComponent(new EditableObjectComponent(this));
    }
}
```

Your own component is a class that implements `IObservableComponent`. Its `PropertyChanged` is raised by the owner too, so a component can add properties to a view-model. That is how `RedSharp.Mvvm.Bindings` makes a binding into a property.

## Things you should know

- **Register in the static constructor.** Registrations are cached per type, once. Anything registered after the first instance is created doesn't count for it.
- **Components hear `SetValue`.** `CompareAndSetValue` goes through it, so you're fine. Change a field directly and nobody knows, unless you tell them yourself: call `NotifyComponentsPropertyChanging` before the change and `NotifyComponentsPropertyChanged` after it.
- **`TrackAllProperties` means all.** All instance properties declared by the type, non-public included. Base types register their own.
- **Backup needs a getter and a setter.** Non-public ones are fine. A typo in a property name throws right away, not later.
- **`CancelEdit` restores everything it can.** If a setter throws, the rest are still restored, then the exception comes to you.
- **Own registrations.** Each component has `CreateCache()`. Use it in tests, keep the global cache clean.

## Related packages

- `RedSharp.Mvvm` — observable object and commands.
- `RedSharp.Mvvm.Bindings` — bindings, the way WPF does them.

Source, issues and the rest: https://github.com/Red-Sharp-Group/RedSharp.Mvvm
