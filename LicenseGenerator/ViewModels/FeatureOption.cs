namespace LicenseGenerator.ViewModels;

public sealed class FeatureOption : BaseViewModel
{
    private bool _isSelected;

    public FeatureOption(string name, string code, string description, bool isSelected = false)
    {
        Name = name;
        Code = code;
        Description = description;
        _isSelected = isSelected;
    }

    public string Name { get; }

    public string Code { get; }

    public string Description { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
