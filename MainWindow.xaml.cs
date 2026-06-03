using System.IO;
using System.Windows;
using SvgToPng.ViewModels;

namespace SvgToPng;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext;

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;

        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0 && Path.GetExtension(files[0]).ToLower() == ".svg")
            {
                e.Effects = DragDropEffects.Copy;
            }
        }

        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0)
            {
                var filePath = files[0];
                if (File.Exists(filePath))
                {
                    ViewModel.SvgContent = File.ReadAllText(filePath);
                    ViewModel.LoadSvgFromFile(filePath);
                }
            }
        }
    }

    private void PresetRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.IsPresetMode = true;
        }
    }

    private void CustomRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.IsPresetMode = false;
        }
    }
}
