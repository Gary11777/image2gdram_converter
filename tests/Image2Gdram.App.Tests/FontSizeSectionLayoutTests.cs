using System.Xml.Linq;

namespace Image2Gdram.App.Tests;

/// <summary>Раздел «Размер» вкладки шрифтов — только ячейка; пресет и его кнопки остались на вкладке картинок (N-104).</summary>
public class FontSizeSectionLayoutTests
{
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void Font_size_section_contains_only_the_cell_row()
    {
        XDocument view = Load("FontGeneratorView.xaml");
        XElement size = Marked(view, "Section.Size");
        XElement packing = Marked(view, "Section.Packing");

        Assert.Equal(new[] { "{DynamicResource Label.Cell}" }, LabelsBetween(view, size, packing));

        Assert.DoesNotContain(
            view.Descendants(Presentation + "Button").Where(element => IsBetween(element, size, packing)),
            button => button.Attribute("Content")?.Value is "{DynamicResource Button.SavePreset}"
                or "{DynamicResource Button.RenamePreset}" or "{DynamicResource Button.DeletePreset}");

        XElement cells = Assert.Single(
            view.Descendants(Presentation + "ComboBox"),
            element => IsBetween(element, size, packing));
        Assert.Equal("{Binding Cells}", cells.Attribute("ItemsSource")?.Value);
        Assert.Equal("{Binding Cell}", cells.Attribute("SelectedValue")?.Value);
    }

    [Fact]
    public void Image_size_section_keeps_the_preset_row_and_its_buttons()
    {
        XDocument view = Load("ImageConverterView.xaml");
        XElement size = Marked(view, "Section.Size");
        XElement binarize = Marked(view, "Section.Binarize");

        Assert.Contains("{DynamicResource Label.Preset}", LabelsBetween(view, size, binarize));

        string[] buttons = view.Descendants(Presentation + "Button")
            .Where(element => IsBetween(element, size, binarize))
            .Select(element => element.Attribute("Content")?.Value)
            .Cast<string>()
            .ToArray();
        Assert.Contains("{DynamicResource Button.SavePreset}", buttons);
        Assert.Contains("{DynamicResource Button.RenamePreset}", buttons);
        Assert.Contains("{DynamicResource Button.DeletePreset}", buttons);
    }

    private static string[] LabelsBetween(XContainer root, XNode start, XNode end) =>
        root.Descendants(Presentation + "TextBlock")
            .Where(element => IsBetween(element, start, end))
            .Select(element => element.Attribute("Text")?.Value)
            .Where(value => value is not null && value.StartsWith("{DynamicResource Label.", StringComparison.Ordinal))
            .Cast<string>()
            .ToArray();

    private static XDocument Load(string file) =>
        XDocument.Load(Path.Combine(TestFiles.RepoRoot(), "src", "image2gdram_converter", "Views", file));

    private static XElement Marked(XContainer root, string key) =>
        root.Descendants(Presentation + "TextBlock").Single(element =>
            element.Attribute("Text")?.Value == "{DynamicResource " + key + "}");

    private static bool IsBetween(XNode node, XNode start, XNode end) =>
        XNode.CompareDocumentOrder(start, node) < 0 && XNode.CompareDocumentOrder(node, end) < 0;
}
