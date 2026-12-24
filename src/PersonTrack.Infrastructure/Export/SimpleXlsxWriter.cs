using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace PersonTrack.Infrastructure.Export;

/// <summary>不依赖 Office 或第三方库的最小 XLSX 写入器：inlineStr 字符串、数字单元格、加粗表头。</summary>
public sealed class SimpleXlsxWriter
{
    private readonly List<SimpleXlsxSheet> sheets = new();

    public SimpleXlsxSheet AddSheet(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("工作表名称不能为空。", nameof(name));
        if (name.Length > 31) throw new ArgumentException("工作表名称不能超过 31 个字符。", nameof(name));
        if (name.IndexOfAny(new[] { '\\', '/', '?', '*', '[', ']', ':' }) >= 0)
            throw new ArgumentException("工作表名称包含 Excel 不允许的字符。", nameof(name));
        if (sheets.Any(sheet => sheet.Name == name)) throw new ArgumentException("工作表名称重复：" + name, nameof(name));
        SimpleXlsxSheet created = new(name, sheets.Count + 1);
        sheets.Add(created);
        return created;
    }

    public void Save(string path)
    {
        if (sheets.Count == 0) throw new InvalidOperationException("至少需要一张工作表。");
        string directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        string temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (ZipArchive archive = new(stream, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "[Content_Types].xml", BuildContentTypes());
                WriteEntry(archive, "_rels/.rels", BuildRootRelationships());
                WriteEntry(archive, "xl/workbook.xml", BuildWorkbook());
                WriteEntry(archive, "xl/_rels/workbook.xml.rels", BuildWorkbookRelationships());
                WriteEntry(archive, "xl/styles.xml", STYLES_XML);
                foreach (SimpleXlsxSheet sheet in sheets)
                    WriteEntry(archive, "xl/worksheets/sheet" + sheet.Index + ".xml", sheet.BuildXml());
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private string BuildContentTypes()
    {
        StringBuilder builder = new();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        builder.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        builder.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        builder.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        builder.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        foreach (SimpleXlsxSheet sheet in sheets)
        {
            builder.Append("<Override PartName=\"/xl/worksheets/sheet").Append(sheet.Index)
                .Append(".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }
        builder.Append("</Types>");
        return builder.ToString();
    }

    private static string BuildRootRelationships()
    {
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>"
            + "</Relationships>";
    }

    private string BuildWorkbook()
    {
        StringBuilder builder = new();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" ");
        builder.Append("xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        foreach (SimpleXlsxSheet sheet in sheets)
        {
            builder.Append("<sheet name=\"").Append(Escape(sheet.Name)).Append("\" sheetId=\"").Append(sheet.Index)
                .Append("\" r:id=\"rId").Append(sheet.Index).Append("\"/>");
        }
        builder.Append("</sheets></workbook>");
        return builder.ToString();
    }

    private string BuildWorkbookRelationships()
    {
        StringBuilder builder = new();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        foreach (SimpleXlsxSheet sheet in sheets)
        {
            builder.Append("<Relationship Id=\"rId").Append(sheet.Index).Append("\" ");
            builder.Append("Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" ");
            builder.Append("Target=\"worksheets/sheet").Append(sheet.Index).Append(".xml\"/>");
        }
        builder.Append("<Relationship Id=\"rId").Append(sheets.Count + 1).Append("\" ");
        builder.Append("Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        builder.Append("</Relationships>");
        return builder.ToString();
    }

    private static void WriteEntry(ZipArchive archive, string name, string text)
    {
        ZipArchiveEntry entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using StreamWriter writer = new(entry.Open(), new UTF8Encoding(false));
        writer.Write(text);
    }

    internal static string Escape(string text)
    {
        StringBuilder builder = new(text.Length + 16);
        foreach (char character in text)
        {
            switch (character)
            {
                case '&': builder.Append("&amp;"); break;
                case '<': builder.Append("&lt;"); break;
                case '>': builder.Append("&gt;"); break;
                case '"': builder.Append("&quot;"); break;
                case '\'': builder.Append("&apos;"); break;
                default:
                    if (character == '\t' || character == '\n' || character == '\r' || character >= 0x20)
                        builder.Append(character);
                    break;
            }
        }
        return builder.ToString();
    }

    private const string STYLES_XML = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <fonts count="2">
            <font><sz val="11"/><name val="Microsoft YaHei"/></font>
            <font><b/><sz val="11"/><name val="Microsoft YaHei"/></font>
          </fonts>
          <fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills>
          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="2">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;
}

/// <summary>一张工作表。AddHeaderRow 使用加粗样式，AddRow 支持 null、字符串、数字和布尔。</summary>
public sealed class SimpleXlsxSheet
{
    private readonly List<(bool IsHeader, object?[] Cells)> rows = new();
    private readonly int[] column_widths = new int[64];

    internal SimpleXlsxSheet(string name, int index)
    {
        Name = name;
        Index = index;
    }

    public string Name { get; }
    public int Index { get; }
    public int RowCount => rows.Count;

    public void AddHeaderRow(params string[] cells)
    {
        rows.Add((true, cells.Cast<object?>().ToArray()));
        TrackWidths(cells.Cast<object?>().ToArray());
    }

    public void AddRow(params object?[] cells)
    {
        rows.Add((false, cells));
        TrackWidths(cells);
    }

    private void TrackWidths(object?[] cells)
    {
        for (int column = 0; column < cells.Length && column < column_widths.Length; column++)
        {
            string text = cells[column]?.ToString() ?? "";
            int width = 0;
            foreach (char character in text) width += character > 0x2E80 ? 2 : 1;
            column_widths[column] = Math.Max(column_widths[column], Math.Min(width, 60));
        }
    }

    internal string BuildXml()
    {
        StringBuilder builder = new();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        builder.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        builder.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"topLeft\" state=\"frozen\"/></sheetView></sheetViews>");
        builder.Append("<cols>");
        for (int column = 0; column < column_widths.Length; column++)
        {
            if (column_widths[column] == 0) continue;
            int width = Math.Clamp(column_widths[column] + 2, 8, 62);
            builder.Append("<col min=\"").Append(column + 1).Append("\" max=\"").Append(column + 1)
                .Append("\" width=\"").Append(width).Append("\" customWidth=\"1\"/>");
        }
        builder.Append("</cols><sheetData>");
        for (int row_index = 0; row_index < rows.Count; row_index++)
        {
            (bool is_header, object?[] cells) = rows[row_index];
            builder.Append("<row r=\"").Append(row_index + 1).Append("\">");
            for (int column = 0; column < cells.Length; column++)
            {
                string reference = GetColumnName(column) + (row_index + 1).ToString(CultureInfo.InvariantCulture);
                string style = is_header ? " s=\"1\"" : "";
                builder.Append("<c r=\"").Append(reference).Append("\"").Append(style);
                object? value = cells[column];
                if (value is null)
                {
                    builder.Append("/>");
                }
                else if (value is sbyte || value is byte || value is short || value is ushort || value is int || value is uint
                    || value is long || value is ulong || value is float || value is double || value is decimal)
                {
                    builder.Append("><v>").Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append("</v></c>");
                }
                else if (value is bool flag)
                {
                    builder.Append(" t=\"b\"><v>").Append(flag ? "1" : "0").Append("</v></c>");
                }
                else
                {
                    builder.Append(" t=\"inlineStr\"><is><t xml:space=\"preserve\">")
                        .Append(SimpleXlsxWriter.Escape(value.ToString() ?? ""))
                        .Append("</t></is></c>");
                }
            }
            builder.Append("</row>");
        }
        builder.Append("</sheetData></worksheet>");
        return builder.ToString();
    }

    private static string GetColumnName(int index)
    {
        StringBuilder builder = new();
        int value = index;
        do
        {
            builder.Insert(0, (char)('A' + value % 26));
            value = value / 26 - 1;
        } while (value >= 0);
        return builder.ToString();
    }
}

