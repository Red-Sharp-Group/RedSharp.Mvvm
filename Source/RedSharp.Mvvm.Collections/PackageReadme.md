# RedSharp.Mvvm.Collections

Observable collections. List, collection, set, dictionary. They tell you when they change. They tell you when their items change. That's the job.

`ObservableCollection<T>` gives you a list and that's where it ends. No ranges, no set, no dictionary, and it has no idea that an item inside it just changed its name. These wrappers do all of it, around the collection you already have.

Works on `.NET Framework 4.8`, `.NET Standard 2.0` and `.NET 8`. WPF and Avalonia bind to them directly.

## What's in the box

| Type | What it does |
|---|---|
| `ObservableListWrapper<T>` | `IList<T>` that notifies. `AddRange`, `InsertRange`, `RemoveRange`. |
| `ObservableCollectionWrapper<T>` | Any `ICollection<T>` that notifies. |
| `ObservableSetWrapper<T>` | `ISet<T>` that notifies. `HashSet<T>` by default. |
| `ObservableDictionaryWrapper<TKey, TValue>` | `IDictionary<TKey, TValue>` that notifies. `Keys` and `Values` notify too. |

Each comes with an interface: `IObservableList<T>`, `IObservableCollection<T>`, `IObservableSet<T>`, `IObservableDictionary<TKey, TValue>`, and read-only versions of them. Put the interface in your view-model, keep the wrapper to yourself.

## List

```csharp
using RedSharp.Mvvm.Collections.Wrappers;

var people = new ObservableListWrapper<PersonViewModel>();

people.Add(ron);
people.AddRange(new[] { leslie, april });
people.RemoveRange(0, 2);
```

Got a list already? Wrap it: `new ObservableListWrapper<PersonViewModel>(existingList)`. After that, change it only through the wrapper. The wrapper can't see what you do behind its back.

## Dictionary

```csharp
var departments = new ObservableDictionaryWrapper<string, int>();

departments["Parks"] = 7;      // added
departments["Parks"] = 8;      // replaced
departments.Remove("Parks");   // removed
```

`Keys` and `Values` are observable collections themselves. Bind a list to them, it'll keep up.

## Item changes

```csharp
people.ItemChanged += (sender, args) =>
    Console.WriteLine($"{args.Item} changed {args.PropertyName}");

ron.Name = "Duke Silver"; // the collection tells you
```

If an item implements `INotifyPropertyChanged`, the collection subscribes to it and raises `ItemChanging` and `ItemChanged`. Remove the item, the subscription goes with it.

## Things you should know

- **Ranges are one call, not one notification.** By default every item gets its own `CollectionChanged` event, because WPF doesn't accept anything else. Change `SupportOptions.RangeNotificationMode` to `Package` for one event per range, or to `Reset` if you just want everybody to start over.
- **No changes from inside a notification.** Modify the collection from its own `CollectionChanged` or `PropertyChanged` handler and you get an `InvalidOperationException`. Item events don't count, the collection isn't changing at that moment.
- **Collection, set and dictionary keep the insertion order.** Whatever order the wrapped `HashSet` or `Dictionary` uses internally, you see the items in the order you added them. UI needs indexes, indexes need an order.
- **`Count` and `Item[]` notify.** Bind to `Count`, bind to `Items[0]`, it works.
- **Editing through the non-generic `IList` is off.** It exists for UI frameworks to read. A `DataGrid` won't add rows by itself. Add them yourself, with the typed methods.

## Related packages

- `RedSharp.Mvvm` — observable object and commands.
- `RedSharp.Mvvm.Components` — change tracking and edit-with-cancel for view-models.
- `RedSharp.Mvvm.Bindings` — bindings, the way WPF does them.

Source, issues and the rest: https://github.com/Red-Sharp-Group/RedSharp.Mvvm
