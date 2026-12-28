using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using LicenseGenerator.Services;

namespace LicenseGenerator.ViewModels;

public sealed class MainViewModel : BaseViewModel
{
    private readonly LicenseGeneratorService _licenseGeneratorService = new();
    private string _machineCode = string.Empty;
    private DateTime? _expireDate = DateTime.Today.AddYears(1);
    private string _customer = string.Empty;
    private string _licenseCode = string.Empty;
    private string _statusMessage = "请输入客户机器码与授权信息，然后生成授权码。";
    private bool _isBusy;
    private bool _hasError;

    public MainViewModel()
    {
        Features = new ObservableCollection<FeatureOption>
        {
            new("基础版", "Basic", "数据导入、数据查看与基础分析", true),
            new("专业版", "Professional", "高级分析、图表看板与模板管理", true),
            new("导出功能", "Export", "Excel 导出、报表输出与共享", true)
        };

        foreach (var feature in Features)
        {
            feature.PropertyChanged += OnFeatureChanged;
        }

        GenerateCommand = new RelayCommand(GenerateLicense, () => !IsBusy);
        CopyCommand = new RelayCommand(CopyLicense, () => !string.IsNullOrWhiteSpace(LicenseCode));
        ClearCommand = new RelayCommand(Clear);
    }

    public ObservableCollection<FeatureOption> Features { get; }

    public string MachineCode
    {
        get => _machineCode;
        set
        {
            if (SetProperty(ref _machineCode, value))
            {
                OnPropertyChanged(nameof(NormalizedMachineCode));
            }
        }
    }

    public string NormalizedMachineCode => _licenseGeneratorService.NormalizeMachineCode(MachineCode);

    public DateTime? ExpireDate
    {
        get => _expireDate;
        set => SetProperty(ref _expireDate, value);
    }

    public string Customer
    {
        get => _customer;
        set => SetProperty(ref _customer, value);
    }

    public string LicenseCode
    {
        get => _licenseCode;
        private set
        {
            if (SetProperty(ref _licenseCode, value))
            {
                CopyCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                GenerateCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool HasError
    {
        get => _hasError;
        private set => SetProperty(ref _hasError, value);
    }

    public RelayCommand GenerateCommand { get; }

    public RelayCommand CopyCommand { get; }

    public ICommand ClearCommand { get; }

    private void GenerateLicense()
    {
        try
        {
            IsBusy = true;
            HasError = false;

            if (ExpireDate is null)
            {
                throw new InvalidOperationException("请选择到期时间。");
            }

            var selectedFeatures = Features
                .Where(feature => feature.IsSelected)
                .Select(feature => feature.Code)
                .ToArray();

            LicenseCode = _licenseGeneratorService.GenerateLicense(
                MachineCode,
                ExpireDate.Value,
                Customer,
                selectedFeatures);

            var verified = _licenseGeneratorService.DecryptForVerification(LicenseCode);
            StatusMessage = $"授权码已生成，可用于客户 {verified.Customer}，有效期至 {verified.ExpireDate:yyyy-MM-dd}。";
        }
        catch (Exception exception)
        {
            HasError = true;
            StatusMessage = exception.GetBaseException().Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void CopyLicense()
    {
        try
        {
            Clipboard.SetText(LicenseCode);
            HasError = false;
            StatusMessage = "授权码已复制到剪贴板。";
        }
        catch (Exception exception)
        {
            HasError = true;
            StatusMessage = $"复制失败：{exception.GetBaseException().Message}";
        }
    }

    private void Clear()
    {
        MachineCode = string.Empty;
        Customer = string.Empty;
        ExpireDate = DateTime.Today.AddYears(1);
        LicenseCode = string.Empty;
        HasError = false;
        StatusMessage = "已清空输入，请重新填写授权信息。";

        foreach (var feature in Features)
        {
            feature.IsSelected = true;
        }
    }

    private void OnFeatureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FeatureOption.IsSelected))
        {
            OnPropertyChanged(nameof(Features));
        }
    }
}
