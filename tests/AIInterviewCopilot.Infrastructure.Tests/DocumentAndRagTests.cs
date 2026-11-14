using System.IO;
using System.Text;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Infrastructure.Documents;
using AIInterviewCopilot.Infrastructure.Rag;
using Xunit;

namespace AIInterviewCopilot.Infrastructure.Tests;

public class DocumentAndRagTests
{
    [Fact]
    public async Task DocumentExtractor_ExtractsSkillsFromPlainTextResume()
    {
        var extractor = new DocumentExtractor();
        string resumeText = @"
John Doe - Senior Full-Stack .NET Lead
10+ years of experience building distributed systems with C#, ASP.NET Core, Microservices, CQRS, and Azure.
Database expertise: SQL Server and MongoDB.
Containerization: Docker and Kubernetes.
";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(resumeText));
        var content = await extractor.ExtractAsync(stream, "resume.txt");

        Assert.Equal(DocumentFormatType.Txt, content.Format);
        Assert.Contains("C#", content.ExtractedSkills);
        Assert.Contains("Microservices", content.ExtractedSkills);
        Assert.Contains("CQRS", content.ExtractedSkills);
        Assert.Contains("Azure", content.ExtractedSkills);
        Assert.NotEmpty(content.ExtractedExperience);
    }

    [Fact]
    public async Task LocalVectorStore_RetrievesRelevantContext_WithoutCrossProjectMixing()
    {
        var vectorStore = new LocalVectorStore();

        var jettDocId = Guid.NewGuid();
        var healthcareDocId = Guid.NewGuid();

        var chunks = new List<DocumentChunk>
        {
            new(jettDocId, "The JETT Visa Platform uses CQRS and MongoDB with Azure Service Bus for 2M+ visa leads at Musafir.com.", 0, "Architecture"),
            new(healthcareDocId, "The HealthCore platform manages patient EHR records with HL7 FHIR and PostgreSQL.", 0, "HealthCore")
        };

        await vectorStore.AddChunksAsync(chunks);

        var searchResults = await vectorStore.SearchSimilarAsync("How did you handle CQRS and visa document processing in your Musafir project?", 2);

        Assert.NotEmpty(searchResults);
        var topResult = searchResults[0];

        // Should retrieve JETT Visa Platform chunk as highest similarity
        Assert.Equal(jettDocId, topResult.Chunk.DocumentId);
        Assert.Contains("JETT Visa Platform", topResult.Chunk.Text);
        Assert.Contains("CQRS", topResult.Chunk.Text);
    }
}
