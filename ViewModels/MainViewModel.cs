using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SkiaSharp;
using Svg.Skia;
using SvgToPng.Models;
using SvgToPng.Services;

namespace SvgToPng.ViewModels;

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}

public class MainViewModel : INotifyPropertyChanged
{
    private string _svgContent = string.Empty;
    private string _svgFilePath = string.Empty;
    private BitmapSource? _previewImage;
    private string _statusText = "就绪";
    private string _originalSizeText = "未加载";
    private string _outputSizeText = "-";
    private bool _isPresetMode = true;
    private SKSvg? _currentSvg;
    private float _originalWidth;
    private float _originalHeight;

    public MainViewModel()
    {
        Settings = new ExportSettings();
        Settings.PropertyChanged += OnSettingsChanged;

        OpenFileCommand = new RelayCommand(_ => OpenFile());
        PasteSvgCommand = new RelayCommand(_ => PasteSvg());
        ClearCommand = new RelayCommand(_ => Clear());
        SavePngCommand = new RelayCommand(_ => SavePng(), _ => _currentSvg != null);
        SaveSvgCommand = new RelayCommand(_ => SaveSvg(), _ => !string.IsNullOrWhiteSpace(SvgContent));
        PreviewCommand = new RelayCommand(_ => Preview(), _ => _currentSvg != null);

        PresetScaleCommand = new RelayCommand(param =>
        {
            if (double.TryParse(param?.ToString(), out double scale))
            {
                Settings.ScaleMode = ScaleMode.Preset;
                Settings.ScalePercent = scale;
                IsPresetMode = true;
            }
        });
    }

    public ExportSettings Settings { get; }

    public bool IsPresetMode
    {
        get => _isPresetMode;
        set
        {
            if (_isPresetMode != value)
            {
                _isPresetMode = value;
                Settings.ScaleMode = value ? ScaleMode.Preset : ScaleMode.Custom;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsCustomMode));
            }
        }
    }

    public bool IsCustomMode => !_isPresetMode;

    public string SvgContent
    {
        get => _svgContent;
        set
        {
            _svgContent = value;
            OnPropertyChanged();
            LoadSvgFromContent(value);
        }
    }

    public string SvgFilePath
    {
        get => _svgFilePath;
        set { _svgFilePath = value; OnPropertyChanged(); }
    }

    public BitmapSource? PreviewImage
    {
        get => _previewImage;
        set { _previewImage = value; OnPropertyChanged(); }
    }

    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    public string OriginalSizeText
    {
        get => _originalSizeText;
        set { _originalSizeText = value; OnPropertyChanged(); }
    }

    public string OutputSizeText
    {
        get => _outputSizeText;
        set { _outputSizeText = value; OnPropertyChanged(); }
    }

    public ICommand OpenFileCommand { get; }
    public ICommand PasteSvgCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand SavePngCommand { get; }
    public ICommand SaveSvgCommand { get; }
    public ICommand PreviewCommand { get; }
    public ICommand PresetScaleCommand { get; }

    public void LoadSvgFromFile(string filePath)
    {
        try
        {
            var (svg, width, height) = SvgConverter.LoadSvg(filePath);
            _currentSvg = svg;
            _originalWidth = width;
            _originalHeight = height;
            SvgFilePath = filePath;
            OriginalSizeText = $"{width} x {height} px";
            StatusText = $"已加载: {Path.GetFileName(filePath)}";
            UpdateOutputSize();
        }
        catch (Exception ex)
        {
            StatusText = $"加载失败: {ex.Message}";
            _currentSvg = null;
        }
    }

    private void LoadSvgFromContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            _currentSvg = null;
            OriginalSizeText = "未加载";
            PreviewImage = null;
            return;
        }

        try
        {
            var (svg, width, height) = SvgConverter.LoadSvg(content);
            _currentSvg = svg;
            _originalWidth = width;
            _originalHeight = height;
            SvgFilePath = string.Empty;
            OriginalSizeText = $"{width} x {height} px";
            StatusText = "已从代码加载SVG";
            UpdateOutputSize();
        }
        catch (Exception ex)
        {
            StatusText = $"解析失败: {ex.Message}";
            _currentSvg = null;
        }
    }

    private void OpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "SVG文件 (*.svg)|*.svg|所有文件 (*.*)|*.*",
            Title = "选择SVG文件"
        };

        if (dialog.ShowDialog() == true)
        {
            SvgContent = File.ReadAllText(dialog.FileName);
            LoadSvgFromFile(dialog.FileName);
        }
    }

    private void PasteSvg()
    {
        if (Clipboard.ContainsText())
        {
            SvgContent = Clipboard.GetText();
        }
        else
        {
            StatusText = "剪贴板中没有文本内容";
        }
    }

    private void Clear()
    {
        SvgContent = string.Empty;
        _currentSvg = null;
        SvgFilePath = string.Empty;
        PreviewImage = null;
        OriginalSizeText = "未加载";
        OutputSizeText = "-";
        StatusText = "已清空";
    }

    private void Preview()
    {
        if (_currentSvg == null) return;

        try
        {
            var (width, height) = CalculateOutputSize();
            var bitmap = SvgConverter.RenderToBitmap(_currentSvg, width, height, Settings.StrictResolution, _originalWidth, _originalHeight);
            PreviewImage = SvgConverter.ToBitmapSource(bitmap);
            StatusText = "预览已更新";
        }
        catch (Exception ex)
        {
            StatusText = $"预览失败: {ex.Message}";
        }
    }

    private void SavePng()
    {
        if (_currentSvg == null) return;

        var dialog = new SaveFileDialog
        {
            Filter = "PNG图片 (*.png)|*.png",
            Title = "保存PNG文件",
            FileName = !string.IsNullOrEmpty(SvgFilePath) ? Path.ChangeExtension(Path.GetFileName(SvgFilePath), ".png") : "output.png"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var (width, height) = CalculateOutputSize();
                var bitmap = SvgConverter.RenderToBitmap(_currentSvg, width, height, Settings.StrictResolution, _originalWidth, _originalHeight);
                SvgConverter.SavePng(bitmap, dialog.FileName);
                StatusText = $"已保存: {dialog.FileName}";
            }
            catch (Exception ex)
            {
                StatusText = $"保存失败: {ex.Message}";
            }
        }
    }

    private void SaveSvg()
    {
        if (string.IsNullOrWhiteSpace(SvgContent)) return;

        var dialog = new SaveFileDialog
        {
            Filter = "SVG文件 (*.svg)|*.svg",
            Title = "保存SVG文件",
            FileName = !string.IsNullOrEmpty(SvgFilePath) ? Path.GetFileName(SvgFilePath) : "output.svg"
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                File.WriteAllText(dialog.FileName, SvgContent);
                StatusText = $"已保存: {dialog.FileName}";
            }
            catch (Exception ex)
            {
                StatusText = $"保存失败: {ex.Message}";
            }
        }
    }

    private (int width, int height) CalculateOutputSize()
    {
        if (Settings.ScaleMode == ScaleMode.Preset)
        {
            double scale = Settings.ScalePercent / 100.0;
            return ((int)(_originalWidth * scale), (int)(_originalHeight * scale));
        }
        else
        {
            return (Settings.CustomWidth, Settings.CustomHeight);
        }
    }

    private void UpdateOutputSize()
    {
        var (width, height) = CalculateOutputSize();
        OutputSizeText = $"{width} x {height} px";
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateOutputSize();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
