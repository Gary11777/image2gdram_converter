using System.Xml.Linq;

namespace Image2Gdram.App.Tests;

/// <summary>Заголовок «Изображение символа» над редактором и подсказка об открытии листа (N-105).</summary>
public class FontEditorHeaderLayoutTests
{
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void The_editor_has_a_static_header_above_the_code_caption()
    {
        XDocument view = Load();
        XElement header = Marked(view, "Section.Glyph");
        XElement caption = view.Descendants(Presentation + "TextBlock")
            .Single(element => element.Attribute("Text")?.Value == "{Binding Editor.Caption}");
        XElement editor = view.Descendants()
            .Single(element => element.Attribute(Xaml + "Name")?.Value == "EditorGrid");

        Assert.True(XNode.CompareDocumentOrder(header, caption) < 0);
        Assert.True(XNode.CompareDocumentOrder(caption, editor) < 0);
        Assert.Equal("{StaticResource Section}", header.Attribute("Style")?.Value);
        Assert.Equal("Изображение символа", TestFiles.LoadUiStrings()["Section.Glyph"]);
    }

    [Fact]
    public void The_section_style_is_semibold()
    {
        XDocument view = Load();
        XElement style = view.Descendants(Presentation + "Style")
            .Single(element => element.Attribute(Xaml + "Key")?.Value == "Section");
        XElement weight = style.Elements(Presentation + "Setter")
            .Single(element => element.Attribute("Property")?.Value == "FontWeight");

        Assert.Equal("SemiBold", weight.Attribute("Value")?.Value);
    }

    [Fact]
    public void The_source_area_shows_the_open_sheet_hint_without_a_path()
    {
        XDocument view = Load();
        XElement hint = Marked(view, "Hint.SheetNotOpen");

        Assert.Equal("{Binding ShowSheetHint, Converter={StaticResource BoolToVis}}", hint.Attribute("Visibility")?.Value);
        Assert.Equal("Растровый лист не открыт. Нажмите «Открыть лист...».", TestFiles.LoadUiStrings()["Hint.SheetNotOpen"]);
    }

    private static XDocument Load() =>
        XDocument.Load(Path.Combine(TestFiles.RepoRoot(), "src", "image2gdram_converter", "Views", "FontGeneratorView.xaml"));

    private static XElement Marked(XContainer root, string key) =>
        root.Descendants(Presentation + "TextBlock").Single(element =>
            element.Attribute("Text")?.Value == "{DynamicResource " + key + "}");
}
