using System.Xml.Linq;

namespace Image2Gdram.App.Tests;

/// <summary>GIF frame list has no caption; the whole row hides unless the source is animated (N-102).</summary>
public class FrameRowLayoutTests
{
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void Frame_list_has_no_caption_and_hides_with_the_row()
    {
        XDocument view = Load();
        Assert.DoesNotContain(
            view.Descendants(Presentation + "TextBlock"),
            element => element.Attribute("Text")?.Value == "{DynamicResource Label.Frame}");

        XElement combo = Assert.Single(
            view.Descendants(Presentation + "ComboBox"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Frames}");
        XElement row = Assert.IsType<XElement>(combo.Parent);
        Assert.Equal(Presentation + "Grid", row.Name);
        Assert.Contains("IsAnimated", row.Attribute("Visibility")?.Value ?? "", StringComparison.Ordinal);
        Assert.Null(combo.Attribute("Visibility"));
        Assert.Equal("{Binding SelectedFrame}", combo.Attribute("SelectedItem")?.Value);

        XElement allFrames = Assert.Single(
            view.Descendants(Presentation + "CheckBox"),
            element => element.Attribute("Content")?.Value == "{DynamicResource Check.AllFrames}");
        Assert.Contains("IsAnimated", allFrames.Attribute("Visibility")?.Value ?? "", StringComparison.Ordinal);
        Assert.True(IsBefore(combo, allFrames));
    }

    [Fact]
    public void Frame_combo_and_all_frames_check_appear_once()
    {
        XDocument view = Load();
        Assert.Single(
            view.Descendants(Presentation + "ComboBox"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Frames}");
        Assert.Single(
            view.Descendants(Presentation + "CheckBox"),
            element => element.Attribute("Content")?.Value == "{DynamicResource Check.AllFrames}");
    }

    private static XDocument Load()
    {
        string path = Path.Combine(TestFiles.RepoRoot(), "src", "image2gdram_converter", "Views", "ImageConverterView.xaml");
        return XDocument.Load(path);
    }

    private static bool IsBefore(XNode earlier, XNode later) =>
        XNode.CompareDocumentOrder(earlier, later) < 0;
}
