
namespace Gladia;

public sealed partial class FileManagementClient
{
    /// <summary>
    /// Upload an audio file taken as borrowed memory: the audio is
    /// streamed as the multipart <c>audio</c> part without the SDK copying
    /// it into a <see cref="byte"/> array. <paramref name="request"/> carries
    /// the file name (used for the part content type) with an empty
    /// <c>Audio</c> placeholder.
    /// </summary>
    /// <remarks>
    /// The generated overload takes the audio as a
    /// <see cref="byte"/> array inside <paramref name="request"/>, so a
    /// caller holding it in rented or segmented memory copies it once to
    /// call it. The multipart field construction mirrors the generated
    /// overload, with the file part backed by the borrowed memory instead
    /// of a <see cref="ByteArrayContent"/>.
    /// The audio memory is borrowed: the SDK only reads it while a request
    /// attempt is being sent, never retains or copies it, so it must stay alive
    /// and unmodified until the returned task completes, including any
    /// retries, where each attempt builds a fresh request and content over the
    /// same memory. Authorization, headers, query parameters, timeout, hooks
    /// and retry policy match the generated overload, which is unchanged.
    /// </remarks>
    /// <param name="request">The upload request with an empty <c>Audio</c> placeholder.</param>
    /// <param name="audio">The borrowed audio bytes.</param>
    /// <param name="requestOptions">Per-request overrides such as headers, query parameters, timeout and retries.</param>
    /// <param name="cancellationToken">The token to cancel the operation with.</param>
    /// <exception cref="ApiException">The server returned a non-success status code.</exception>
    public async Task<AudioUploadResponse> FileControllerUploadV2Async(
        FileControllerUploadV2Request2 request,
        ReadOnlyMemory<byte> audio,
        AutoSDKRequestOptions? requestOptions = default,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Audio is { Length: > 0 })
        {
            throw new InvalidOperationException(
                "request.Audio must be empty when the audio is passed as " +
                "borrowed memory; the borrowed memory replaces it.");
        }

        PrepareArguments(client: HttpClient);
        PrepareFileControllerUploadV2Arguments(
            httpClient: HttpClient,
            request: request);
        var authorizations = EndPointSecurityResolver.ResolveAuthorizations(
            availableAuthorizations: Authorizations,
            securityRequirements: s_FileControllerUploadV2SecurityRequirements,
            operationName: nameof(FileControllerUploadV2Async));

        using var timeoutCancellationTokenSource =
            AutoSDKRequestOptionsSupport.CreateTimeoutCancellationTokenSource(
                clientOptions: Options,
                requestOptions: requestOptions,
                cancellationToken: cancellationToken);
        var effectiveCancellationToken =
            timeoutCancellationTokenSource?.Token ?? cancellationToken;
        var maxAttempts = AutoSDKRequestOptionsSupport.GetMaxAttempts(
            clientOptions: Options,
            requestOptions: requestOptions,
            supportsRetry: true);

        HttpRequestMessage CreateHttpRequest()
        {
            var pathBuilder = new PathBuilder(
                path: "/v2/upload",
                baseUri: HttpClient.BaseAddress);

            var path = AutoSDKRequestOptionsSupport.AppendQueryParameters(
                path: pathBuilder.ToString(),
                clientParameters: Options.QueryParameters,
                requestParameters: requestOptions?.QueryParameters);

            var httpRequest = new HttpRequestMessage(
                method: HttpMethod.Post,
                requestUri: new Uri(path, UriKind.RelativeOrAbsolute));
#if NET6_0_OR_GREATER
            httpRequest.Version = System.Net.HttpVersion.Version11;
            httpRequest.VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;
#endif
            foreach (var authorization in authorizations)
            {
                if (authorization.Type == "Http" ||
                    authorization.Type == "OAuth2" ||
                    authorization.Type == "OpenIdConnect")
                {
                    httpRequest.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            scheme: authorization.Name,
                            parameter: authorization.Value);
                }
                else if (authorization.Type == "ApiKey" &&
                         authorization.Location == "Header")
                {
                    httpRequest.Headers.Add(authorization.Name, authorization.Value);
                }
            }

            httpRequest.Content = CreateContent();
            AutoSDKRequestOptionsSupport.ApplyHeaders(
                request: httpRequest,
                clientHeaders: Options.Headers,
                requestHeaders: requestOptions?.Headers);

            PrepareRequest(client: HttpClient, request: httpRequest);
            PrepareFileControllerUploadV2Request(
                httpClient: HttpClient,
                httpRequestMessage: httpRequest,
                request: request);
            return httpRequest;
        }

#pragma warning disable CA1308, CA2000 // Mirrors the generated multipart construction; part ownership passes to the multipart content.
        HttpContent CreateContent()
        {
            // Multipart field construction mirrors the generated overload
            // (extracted from it when this overload was added; keep in sync
            // on regeneration), with the file part backed by the borrowed
            // memory instead of a ByteArrayContent.
            var content = new global::System.Net.Http.MultipartFormDataContent();

                var __contentAudio = new BorrowedRawContent(audio, "application/octet-stream");
                __contentAudio.Headers.ContentType = new global::System.Net.Http.Headers.MediaTypeHeaderValue(
                    request.Audioname is null
                        ? "application/octet-stream"
                        : (global::System.IO.Path.GetExtension(request.Audioname) ?? string.Empty).ToLowerInvariant() switch
                        {
                            ".aac" => "audio/aac",
                            ".flac" => "audio/flac",
                            ".gif" => "image/gif",
                            ".jpeg" => "image/jpeg",
                            ".jpg" => "image/jpeg",
                            ".json" => "application/json",
                            ".m4a" => "audio/mp4",
                            ".mp3" => "audio/mpeg",
                            ".mp4" => "video/mp4",
                            ".mpeg" => "audio/mpeg",
                            ".mpga" => "audio/mpeg",
                            ".oga" => "audio/ogg",
                            ".ogg" => "audio/ogg",
                            ".opus" => "audio/ogg",
                            ".pdf" => "application/pdf",
                            ".png" => "image/png",
                            ".txt" => "text/plain",
                            ".wav" => "audio/wav",
                            ".weba" => "audio/webm",
                            ".webm" => "video/webm",
                            ".webp" => "image/webp",
                            _ => "application/octet-stream",
                        });
                content.Add(
                    content: __contentAudio,
                    name: "\"audio\"",
                    fileName: request.Audioname != null ? $"\"{request.Audioname}\"" : string.Empty);
                if (__contentAudio.Headers.ContentDisposition != null)
                {
                    __contentAudio.Headers.ContentDisposition.FileNameStar = null;
                }

            return content;
        }

#pragma warning restore CA1308, CA2000

        AutoSDKHookContext HookContext(
            HttpRequestMessage httpRequest,
            HttpResponseMessage? response,
            Exception? exception,
            int attempt,
            bool willRetry,
            TimeSpan? retryDelay,
            string retryReason) =>
            AutoSDKRequestOptionsSupport.CreateHookContext(
                operationId: "FileControllerUploadV2",
                methodName: nameof(FileControllerUploadV2Async),
                pathTemplate: "/v2/upload",
                httpMethod: "POST",
                baseUri: BaseUri,
                request: httpRequest,
                response: response,
                exception: exception,
                clientOptions: Options,
                requestOptions: requestOptions,
                attempt: attempt,
                maxAttempts: maxAttempts,
                willRetry: willRetry,
                retryDelay: retryDelay,
                retryReason: retryReason,
                cancellationToken: effectiveCancellationToken);

        for (var attempt = 1; ; attempt++)
        {
            using var httpRequest = CreateHttpRequest();
            await AutoSDKRequestOptionsSupport.OnBeforeRequestAsync(
                clientOptions: Options,
                context: HookContext(
                    httpRequest, null, null, attempt,
                    willRetry: false, retryDelay: null, retryReason: string.Empty))
                .ConfigureAwait(false);

            HttpResponseMessage httpResponse;
            try
            {
                httpResponse = await HttpClient.SendAsync(
                    request: httpRequest,
                    completionOption: HttpCompletionOption.ResponseContentRead,
                    cancellationToken: effectiveCancellationToken).ConfigureAwait(false);
            }
#pragma warning disable CA1031 // The hook must observe every send failure; the original exception is rethrown or retried.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                var willRetry = attempt < maxAttempts &&
                    exception is HttpRequestException &&
                    !effectiveCancellationToken.IsCancellationRequested;
                var retryDelay = willRetry
                    ? AutoSDKRequestOptionsSupport.GetRetryDelay(
                        clientOptions: Options,
                        requestOptions: requestOptions,
                        response: null,
                        attempt: attempt)
                    : (TimeSpan?)null;
                await AutoSDKRequestOptionsSupport.OnAfterErrorAsync(
                    clientOptions: Options,
                    context: HookContext(
                        httpRequest, null, exception, attempt,
                        willRetry, retryDelay, retryReason: "exception"))
                    .ConfigureAwait(false);
                if (!willRetry)
                {
                    throw;
                }

                await AutoSDKRequestOptionsSupport.DelayBeforeRetryAsync(
                    retryDelay: retryDelay ?? TimeSpan.Zero,
                    cancellationToken: effectiveCancellationToken).ConfigureAwait(false);
                continue;
            }

            using (httpResponse)
            {
                if (attempt < maxAttempts &&
                    AutoSDKRequestOptionsSupport.ShouldRetryStatusCode(httpResponse.StatusCode))
                {
                    var retryDelay = AutoSDKRequestOptionsSupport.GetRetryDelay(
                        clientOptions: Options,
                        requestOptions: requestOptions,
                        response: httpResponse,
                        attempt: attempt);
                    await AutoSDKRequestOptionsSupport.OnAfterErrorAsync(
                        clientOptions: Options,
                        context: HookContext(
                            httpRequest, httpResponse, null, attempt,
                            willRetry: true, retryDelay,
                            retryReason: "status:" + ((int)httpResponse.StatusCode)
                                .ToString(System.Globalization.CultureInfo.InvariantCulture)))
                        .ConfigureAwait(false);
                    await AutoSDKRequestOptionsSupport.DelayBeforeRetryAsync(
                        retryDelay: retryDelay,
                        cancellationToken: effectiveCancellationToken).ConfigureAwait(false);
                    continue;
                }

                ProcessResponse(client: HttpClient, response: httpResponse);
                ProcessFileControllerUploadV2Response(
                    httpClient: HttpClient,
                    httpResponseMessage: httpResponse);
                var content = httpResponse.Content is null
                    ? string.Empty
                    : await httpResponse.Content
                        .ReadAsStringAsync(effectiveCancellationToken)
                        .ConfigureAwait(false);
                ProcessResponseContent(
                    client: HttpClient,
                    response: httpResponse,
                    content: ref content);
                ProcessFileControllerUploadV2ResponseContent(
                    httpClient: HttpClient,
                    httpResponseMessage: httpResponse,
                    content: ref content);
                if (!httpResponse.IsSuccessStatusCode)
                {
                    await AutoSDKRequestOptionsSupport.OnAfterErrorAsync(
                        clientOptions: Options,
                        context: HookContext(
                            httpRequest, httpResponse, null, attempt,
                            willRetry: false, retryDelay: null, retryReason: string.Empty))
                        .ConfigureAwait(false);
                    throw ApiException.Create(
                        statusCode: httpResponse.StatusCode,
                        message: content.Length > 0
                            ? content
                            : httpResponse.ReasonPhrase ?? string.Empty,
                        innerException: null,
                        responseBody: content,
                        responseHeaders: httpResponse.Headers.ToDictionary(
                            h => h.Key,
                            h => h.Value));
                }

                await AutoSDKRequestOptionsSupport.OnAfterSuccessAsync(
                    clientOptions: Options,
                    context: HookContext(
                        httpRequest, httpResponse, null, attempt,
                        willRetry: false, retryDelay: null, retryReason: string.Empty))
                    .ConfigureAwait(false);

                return AudioUploadResponse.FromJson(content, JsonSerializerContext)
                    ?? throw new InvalidOperationException(
                        $"Response deserialization failed for \"{content}\"");
            }
        }
    }
}
