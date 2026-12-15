using Lastro.ViewModels;

namespace Lastro.Views;

public partial class OperarPage : ContentPage
{
    readonly OperarViewModel _vm;

    public OperarPage(OperarViewModel vm)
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
