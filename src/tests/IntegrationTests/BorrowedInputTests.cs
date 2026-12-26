using System.Net;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;

namespace Gladia.IntegrationTests;

[TestClass]
public sealed class BorrowedInputTests
{

    private static HttpResponseMessage OkResponse() => new(HttpStatusCode.OK)
    {
        Content = new StringContent(
            """{"audio_url":"https://example.com/a.wav","audio_metadata":{"id":"550e8400-e29b-41d4-a716-446655440000","filename":"recording.wav","extension":"wav","size":1,"audio_duration":1.0,"number_of_channels":1}}""",
            Encoding.UTF8,
            "application/json"),
    };

    [TestMethod]
    public async Task BorrowedAudio_SendsExactMultipartFilePart()
    {
        var backing = new byte[200_011];
        for (var i = 0; i < backing.Length; i++)
        {
            backing[i] = (byte)(i * 17 % 241);
        }

        ReadOnlyMemory<byte> audio = backing.AsMemory(7, 150_001);
        byte[]? body = null;
        string? contentType = null;
        Uri? requestUri = null;
        var handler = new StubHandler(async request =>
        {
            requestUri = request.RequestUri;
            contentType = request.Content!.Headers.ContentType?.ToString();
            body = await request.Content.ReadAsByteArrayAsync();
            return OkResponse();
        });
        using var httpClient = new HttpClient(handler);
        using var client = new GladiaClient("test-key", httpClient);

        var response = await client.FileManagement.FileControllerUploadV2Async(
            new FileControllerUploadV2Request2 { Audioname = "recording.wav" }, audio);

        contentType.Should().StartWith("multipart/form-data; boundary=");
        body.Should().NotBeNull();
        // The exact borrowed bytes appear verbatim as the file part.
        body!.AsSpan().IndexOf(audio.Span).Should().BeGreaterThan(0);
        var text = Encoding.UTF8.GetString(body);
        requestUri!.AbsolutePath.Should().Be("/v2/upload");
        response.AudioUrl.Should().Be("https://example.com/a.wav");
        text.Should().Contain("name=\"audio\"; filename=\"recording.wav\"");
        text.Should().Contain("Content-Type: audio/wav");
    }

    [TestMethod]
    public async Task BorrowedAudio_ErrorResponse_ThrowsApiException()
    {
        var handler = new StubHandler(async request =>
        {
            _ = await request.Content!.ReadAsByteArrayAsync();
            return new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("""{"error":"bad audio"}"""),
            };
        });
        using var httpClient = new HttpClient(handler);
        using var client = new GladiaClient("test-key", httpClient);

        Func<Task> act = async () => await client.FileManagement.FileControllerUploadV2Async(
            new FileControllerUploadV2Request2 { Audioname = "recording.wav" },
            new byte[] { 9, 9, 9 }.AsMemory());

        var exception = await act.Should().ThrowAsync<ApiException>();
        exception.Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task BorrowedAudio_AllocationGuard_OneMiB()
    {
        var audio = new byte[1024 * 1024];
        for (var i = 0; i < audio.Length; i++)
        {
            audio[i] = (byte)(i % 251);
        }

        long receivedBytes = 0;
        var handler = new StubHandler(async request =>
        {
            await request.Content!.CopyToAsync(new CountingStream(
                count => receivedBytes += count));
            return OkResponse();
        });
        using var httpClient = new HttpClient(handler);
        using var client = new GladiaClient("test-key", httpClient);

        for (var i = 0; i < 3; i++)
        {
            var response = await client.FileManagement.FileControllerUploadV2Async(
            new FileControllerUploadV2Request2 { Audioname = "recording.wav" }, audio.AsMemory());
        }

        const int iterations = 10;
        var before = GC.GetTotalAllocatedBytes(precise: true);
        for (var i = 0; i < iterations; i++)
        {
            var response = await client.FileManagement.FileControllerUploadV2Async(
            new FileControllerUploadV2Request2 { Audioname = "recording.wav" }, audio.AsMemory());
        }

        var allocatedPerOp = (GC.GetTotalAllocatedBytes(precise: true) - before) / iterations;
        Console.WriteLine(
            $"Borrowed 1 MiB audio multipart: {allocatedPerOp} B/op, " +
            $"body bytes per op: {receivedBytes / (iterations + 3)}");
        allocatedPerOp.Should().BeLessThan(64 * 1024);
    }


    private sealed class StubHandler(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => respond(request);
    }

    private sealed class CountingStream(Action<long> onWrite) : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
            => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin)
            => throw new NotSupportedException();

        public override void SetLength(long value)
            => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
            => onWrite(count);

        public override void Write(ReadOnlySpan<byte> buffer)
            => onWrite(buffer.Length);

        public override ValueTask WriteAsync(
            ReadOnlyMemory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            onWrite(buffer.Length);
            return ValueTask.CompletedTask;
        }
    }
}
