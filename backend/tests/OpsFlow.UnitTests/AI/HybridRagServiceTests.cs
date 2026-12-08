using OpsFlow.Infrastructure.AI;

namespace OpsFlow.UnitTests.AI;

public sealed class HybridRagServiceTests
{
    [Fact]
    public void SplitIntoChunks_SplitsLongTextWithOverlap()
    {
        var text = new string('A', 450) + " " + new string('B', 450);
        var chunks = HybridRagService.SplitIntoChunks(text, chunkSize: 400, overlap: 80);

        Assert.True(chunks.Count >= 3);
        Assert.All(chunks, c => Assert.True(c.Length <= 400));
    }

    [Fact]
    public void ComputeLocalEmbedding_ProducesNormalizedVector()
    {
        var vec = ConfigurableEmbeddingService.ComputeLocalEmbedding("VPN gateway MFA troubleshooting guide");
        var magnitude = Math.Sqrt(vec.Sum(v => v * v));

        Assert.Equal(64, vec.Length);
        Assert.InRange(magnitude, 0.99, 1.01);
    }
}
