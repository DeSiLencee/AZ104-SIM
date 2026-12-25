namespace AzureScope.Infrastructure;

// Call only after authorization and parent lookup. The caller owns the transaction.
public static class StorageContent
{
    public static async Task<byte[]> ReadBoundedAsync(Stream source, int simulatorLimit,
        CancellationToken cancellation = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(simulatorLimit);
        using var buffer = new MemoryStream();
        var block = new byte[81920];
        while (true)
        {
            int count = await source.ReadAsync(block.AsMemory(), cancellation);
            if (count == 0) return buffer.ToArray();
            if (count > simulatorLimit - buffer.Length)
                throw new InvalidDataException("Upload exceeds the AzureScope simulator limit.");
            buffer.Write(block, 0, count);
        }
    }
}
