using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SvgToPng.Models;

public enum ScaleMode
{
    Preset,
    Custom
}

public class ExportSettings : INotifyPropertyChanged
{
    private double _scalePercent = 100;
    private int _customWidth = 800;
    private int _customHeight = 600;
    private bool _lockAspectRatio = true;
    private bool _strictResolution = false;
    private ScaleMode _scaleMode = ScaleMode.Preset;

    public double ScalePercent
    {
        get => _scalePercent;
        set { _scalePercent = value; OnPropertyChanged(); }
    }

    public int CustomWidth
    {
        get => _customWidth;
        set { _customWidth = value; OnPropertyChanged(); }
    }

    public int CustomHeight
    {
        get => _customHeight;
        set { _customHeight = value; OnPropertyChanged(); }
    }

    public bool LockAspectRatio
    {
        get => _lockAspectRatio;
        set
        {
            if (_lockAspectRatio != value)
            {
                _lockAspectRatio = value;
                if (value) _strictResolution = false;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StrictResolution));
            }
        }
    }

    public bool StrictResolution
    {
        get => _strictResolution;
        set
        {
            if (_strictResolution != value)
            {
                _strictResolution = value;
                if (value) _lockAspectRatio = false;
                OnPropertyChanged();
                OnPropertyChanged(nameof(LockAspectRatio));
            }
        }
    }

    public ScaleMode ScaleMode
    {
        get => _scaleMode;
        set { _scaleMode = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
