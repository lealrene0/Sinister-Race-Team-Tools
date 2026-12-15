using Lastro.ViewModels;

namespace Lastro.Views;

public partial class GastosPage : ContentPage
{
    readonly GastosViewModel _vm;

    public GastosPage(GastosViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarCommand.ExecuteAsync(null);
    }
}
