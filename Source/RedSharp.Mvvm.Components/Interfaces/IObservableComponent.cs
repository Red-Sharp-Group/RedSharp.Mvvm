using System.ComponentModel;

namespace RedSharp.Mvvm.Components.Interfaces
{
    public interface IObservableComponent : INotifyPropertyChanging, INotifyPropertyChanged
    {
        void OwnerPropertyChanging<TValue>(TValue value, string propertyName);

        void OwnerPropertyChanged<TValue>(TValue value, string propertyName);
    }
}
