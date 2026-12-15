using Lastro.ViewModels;

namespace Lastro.Views;

public partial class MetasPage : ContentPage
{
    readonly MetasViewModel _vm;

    public MetasPage(MetasViewModel vm)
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
