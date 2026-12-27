#pragma warning disable CS8602 // Avalonia 源生成的 x:Name 控件字段可空

using System.Linq;

using Avalonia.Controls;
using Avalonia.Interactivity;

using BBDown.Core.Download;

namespace BBDown.GUI;

public partial class MainWindow
{
    internal void InitializeUposHostBox( )
    {
        UposHostBox.Items.Add(CreateUposChoiceItem(DownloadNodes.Default, "默认节点 · 腾讯云"));
        UposHostBox.Items.Add(CreateUposChoiceItem(UposChoice.Keep, "保留接口下发的地址"));
        UposHostBox.Items.Add(CreateUposChoiceItem(UposChoice.KeepPcdn, "保留带端口的 PCDN 地址"));
        foreach (var node in DownloadNodes.All)
        {
            if (node.Id == DownloadNodes.DefaultNodeId)
            {
                continue;
            }

            UposHostBox.Items.Add(CreateUposChoiceItem($"[{node.Id}]", node.Provider));
        }
    }

    private static ComboBoxItem CreateUposChoiceItem(string value, string tip)
    {
        var item = new ComboBoxItem { Content = value };
        ToolTip.SetTip(item, tip);
        return item;
    }

    private void UposHostSelectionChanged(object? o, SelectionChangedEventArgs e)
    {
        if (UposHostBox.SelectedItem is ComboBoxItem { Content: string selected })
        {
            UposHostBox.Text = selected;
        }

        AvailabilityInputChanged(o, e);
    }

    private string ReadUposHost( )
    {
        return UposHostBox.Text?.Trim( ) ?? "";
    }

    private void ApplyUposHost(string value)
    {
        var text = value.Length == 0 ? DownloadNodes.Default : value;
        UposHostBox.SelectedItem = null;
        foreach (var item in UposHostBox.Items.Cast<ComboBoxItem>( ))
        {
            if ((item.Content as string) == text)
            {
                UposHostBox.SelectedItem = item;
                break;
            }
        }

        UposHostBox.Text = text;
    }
}
