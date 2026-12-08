using System.ComponentModel;
using System.Reflection;
using ModelContextProtocol;
using ToolShed.Mcp;
using ToolShed.Mcp.Tools;
using ToolShed.Rag;

namespace ToolShed.Mcp.Tests;

/// <summary>
/// Zadanie R2 (projekt S06). Czerwone na starcie (s06-start), zielone po zrobieniu count_complaints.
/// Nie zmieniaj tych testów, żeby przeszły. Własne testy dopisuj w nowych plikach.
/// </summary>
public class Todo_CountComplaintsTests
{
    private static ComplaintData Data()
    {
        var root = RagOptions.FindRepoRoot(AppContext.BaseDirectory)!;
        return ComplaintData.Load(Path.Combine(root, "docs", "baza-wiedzy", "dane", "reklamacje-2026.csv"));
    }

    [Fact]
    public void Todo_counts_complaints_in_a_month()
    {
        var expected = Data().Rows.Count(r => r.Date.Year == 2026 && r.Date.Month == 10);

        var result = ComplaintTools.CountComplaints(Data(), "2026-10");

        Assert.Equal(expected, result.Count);
        Assert.Equal(expected, result.ByType.Values.Sum());
    }

    [Fact]
    public void Todo_filters_by_point_ignoring_case()
    {
        var expected = Data().Rows.Count(r => r.Date.Month == 10 && r.Point == "Gdańsk");

        var result = ComplaintTools.CountComplaints(Data(), "2026-10", point: "gdańsk");

        Assert.Equal(expected, result.Count);
    }

    [Fact]
    public void Todo_bad_month_gives_readable_error()
    {
        var ex = Assert.Throws<McpException>(() => ComplaintTools.CountComplaints(Data(), "październik"));

        Assert.Contains("RRRR-MM", ex.Message);
    }

    [Fact]
    public void Todo_tool_has_a_real_description()
    {
        var d = typeof(ComplaintTools).GetMethod(nameof(ComplaintTools.CountComplaints))!
            .GetCustomAttribute<DescriptionAttribute>()!.Description;

        Assert.NotEqual("TODO", d);
        Assert.True(d.Length > 40, "Opis ma powiedzieć modelowi, kiedy użyć narzędzia i co zwraca.");
    }
}
