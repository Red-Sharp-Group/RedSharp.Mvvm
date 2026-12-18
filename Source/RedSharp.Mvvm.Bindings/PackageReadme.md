# RedSharp.Mvvm.Bindings

Bindings between objects. In code. Without a UI framework.

You have an object. It has a property. That property holds another object, which has a property you actually care about. When any of them changes, you want to know. That's a binding. This package does that and nothing else.

Works on `.NET Framework 4.8`, `.NET Standard 2.0` and `.NET 8`. Anything that implements `INotifyPropertyChanged` will do.

## Binding expression

```csharp
using RedSharp.Mvvm.Bindings.Helpers;

var city = customer.Bind(x => x.Address)
                   .Bind(x => x.City)
                   .CompleteExpression();

city.PropertyChanged += (sender, args) => Console.WriteLine(city.Value);

customer.Address = new Address { City = "Pawnee" }; // prints "Pawnee"
customer.Address.City = "Eagleton";                  // prints "Eagleton"

city.Value = "Pawnee"; // two-way: writes into customer.Address.City
```

One `Bind` per step. `x => x.Address.City` in a single lambda is rejected, because the binding would never hear about the `Address` change. Chain the steps instead.

## Converting

```csharp
var title = customer.Bind(x => x.Name)
                    .Convert(name => $"Customer: {name}")
                    .CompleteExpression();
```

After `Convert` the expression is read-only. A converter goes one way. So does a breakfast.

## Binding as a component

Want the bound value to be a property of your view-model, with its own `PropertyChanged`? Make it a component and attach it to a `CompositeObservableObject`.

```csharp
public class OrderViewModel : CompositeObservableObject
{
    private readonly BindingComponent<string> _city;

    public OrderViewModel(Customer customer)
    {
        _city = customer.Bind(x => x.Address)
                        .Bind(x => x.City)
                        .CompleteComponent(nameof(City));

        AttachInternalComponent(_city);
    }

    public string City => _city.Value; // OrderViewModel raises PropertyChanged("City")
}
```

## Things you should know

- **Dispose what you create.** The expression is subscribed to your objects, so they keep it alive. Nobody will clean up after you.
- **Two-way if there is a setter.** Pass `readOnly: true` to `Bind` if you don't want it.
- **Exceptions go to `Trace`.** A getter or a converter throws, the value stays the last good one. No crash, no notification.
- **Builders are reusable.** Every step returns a new builder. Complete the same one as many times as you like; every expression gets its own chains.
- **`ForceUpdate()`** rereads everything. Use it when somebody changed a value without telling anyone.
- **No expressions?** `Bind` also takes a property name with a getter and a setter. For when a lambda expression is not your thing.

## Related packages

- `RedSharp.Mvvm` — observable object and commands.
- `RedSharp.Mvvm.Collections` — observable collections.

Source, issues and the rest: https://github.com/Red-Sharp-Group/RedSharp.Mvvm
