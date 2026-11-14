using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;

namespace AIInterviewCopilot.Infrastructure.Documents;

public class DocumentExtractor : IDocumentExtractor
{
    public bool CanHandle(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext is ".txt" or ".docx" or ".pdf";
    }

    public async Task<ExtractedDocumentContent> ExtractAsync(Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        string rawText = ext switch
        {
            ".docx" => ExtractDocxText(stream),
            ".pdf" => ExtractPdfText(stream),
            _ => await ExtractPlainTextAsync(stream, cancellationToken)
        };

        var format = ext switch
        {
            ".docx" => DocumentFormatType.Docx,
            ".pdf" => DocumentFormatType.Pdf,
            _ => DocumentFormatType.Txt
        };

        var skills = ExtractSkills(rawText);
        var experience = ExtractExperience(rawText);
        var projects = ExtractProjects(rawText);

        return new ExtractedDocumentContent(
            rawText,
            Path.GetFileNameWithoutExtension(fileName),
            format,
            skills,
            experience,
            projects);
    }

    private static async Task<string> ExtractPlainTextAsync(Stream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync(ct);
    }

    private static string ExtractDocxText(Stream stream)
    {
        var sb = new StringBuilder();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
        {
            var entry = archive.GetEntry("word/document.xml");
            if (entry != null)
            {
                using var entryStream = entry.Open();
                var doc = XDocument.Load(entryStream);
                XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                foreach (var paragraph in doc.Descendants(w + "p"))
                {
                    string pText = string.Join("", paragraph.Descendants(w + "t").Select(t => t.Value));
                    if (!string.IsNullOrWhiteSpace(pText))
                    {
                        sb.AppendLine(pText);
                    }
                }
            }
        }
        return sb.ToString();
    }

    private static string ExtractPdfText(Stream stream)
    {
        // Simple, robust text-stream extraction from standard PDF streams
        var sb = new StringBuilder();
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        byte[] bytes = ms.ToArray();
        string raw = Encoding.Latin1.GetString(bytes);

        var matches = Regex.Matches(raw, @"\((.*?)\)\s*Tj", RegexOptions.Singleline);
        foreach (Match m in matches)
        {
            if (m.Groups.Count > 1)
            {
                sb.Append(m.Groups[1].Value).Append(' ');
            }
        }

        if (sb.Length == 0)
        {
            // Fallback plain string filter
            var textMatches = Regex.Matches(raw, @"BT[\r\n]+(.*?)(ET|$)[\r\n]+", RegexOptions.Singleline);
            foreach (Match m in textMatches)
            {
                sb.AppendLine(m.Groups[1].Value);
            }
        }

        return sb.Length > 0 ? sb.ToString() : "PDF text stream parsed.";
    }

    private static IReadOnlyList<string> ExtractSkills(string text)
    {
        string[] targetKeywords =
        {
            "C#", ".NET", "ASP.NET Core", "Web API", "LINQ", "Entity Framework", "EF Core",
            "Microservices", "CQRS", "Azure", "AWS", "Docker", "Kubernetes", "Angular", "React",
            "SQL Server", "MongoDB", "Redis", "Kafka", "Service Bus", "CI/CD", "GitHub Actions"
        };

        var found = new List<string>();
        foreach (var kw in targetKeywords)
        {
            string pattern = kw.EndsWith("#") || kw.EndsWith("+")
                ? $@"\b{Regex.Escape(kw)}(?=[\s,.;\)]|$)"
                : $@"\b{Regex.Escape(kw)}\b";

            if (Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase))
            {
                found.Add(kw);
            }
        }
        return found;
    }

    private static IReadOnlyList<string> ExtractExperience(string text)
    {
        var list = new List<string>();
        var matches = Regex.Matches(text, @"(\d+\+?\s+years?(?:\s+of)?\s+experience)", RegexOptions.IgnoreCase);
        foreach (Match m in matches)
        {
            list.Add(m.Value);
        }
        return list;
    }

    private static IReadOnlyList<string> ExtractProjects(string text)
    {
        var list = new List<string>();
        var matches = Regex.Matches(text, @"Project:?\s+([A-Za-z0-9\s\-]+)", RegexOptions.IgnoreCase);
        foreach (Match m in matches)
        {
            if (m.Groups.Count > 1)
            {
                list.Add(m.Groups[1].Value.Trim());
            }
        }
        return list;
    }
}
