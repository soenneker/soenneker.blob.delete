using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging;
using Soenneker.Blob.Client.Abstract;
using Soenneker.Blob.Container.Abstract;
using Soenneker.Blob.Delete.Abstract;
using Soenneker.Blob.Fetch.Abstract;
using Soenneker.Extensions.Task;
using Soenneker.Extensions.ValueTask;

namespace Soenneker.Blob.Delete;

/// <inheritdoc cref="IBlobDeleteUtil"/>
public sealed class BlobDeleteUtil : IBlobDeleteUtil
{
    private static readonly Action<ILogger, string, Exception?> _logDeleting =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Beginning deletion of Blob ({url})...", new LogDefineOptions { SkipEnabledCheck = true });

    private static readonly Action<ILogger, string, Exception?> _logDeleted =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Finished deletion of Blob ({url})", new LogDefineOptions { SkipEnabledCheck = true });

    private static readonly Action<ILogger, string, Exception?> _logDeletingContainer =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Beginning deletion of Blob container ({name})...", new LogDefineOptions { SkipEnabledCheck = true });

    private static readonly Action<ILogger, string, Exception?> _logDeletedContainer =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Finished deletion of Blob container ({name})", new LogDefineOptions { SkipEnabledCheck = true });

    private static readonly Action<ILogger, string, Exception?> _logDeletingDirectory =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Beginning deletion of Blob directory ({directory})...", new LogDefineOptions { SkipEnabledCheck = true });

    private static readonly Action<ILogger, string, Exception?> _logDeletedDirectory =
        LoggerMessage.Define<string>(LogLevel.Debug, default, "Finished deletion of Blob directory ({directory})", new LogDefineOptions { SkipEnabledCheck = true });

    private readonly IBlobClientUtil _blobClientUtil;
    private readonly IBlobContainerUtil _blobContainerUtil;
    private readonly IBlobFetchUtil _blobFetchUtil;
    private readonly ILogger<BlobDeleteUtil> _logger;

    public BlobDeleteUtil(IBlobClientUtil blobClientUtil, IBlobContainerUtil blobContainerUtil, IBlobFetchUtil blobFetchUtil, ILogger<BlobDeleteUtil> logger)
    {
        _blobClientUtil = blobClientUtil;
        _blobContainerUtil = blobContainerUtil;
        _blobFetchUtil = blobFetchUtil;
        _logger = logger;
    }

    public async ValueTask<Response<bool>> Delete(string containerName, string relativeUrl, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            _logDeleting(_logger, relativeUrl, null);

        BlobClient blobClient = await _blobClientUtil.Get(containerName, relativeUrl, cancellationToken: cancellationToken).NoSync();

        Response<bool> response = await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken).NoSync();
        // TODO: Handle this response

        if (_logger.IsEnabled(LogLevel.Debug))
            _logDeleted(_logger, relativeUrl, null);

        return response;
    }

    public async ValueTask<bool> DeleteContainer(string containerName, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            _logDeletingContainer(_logger, containerName, null);

        BlobContainerClient containerClient = await _blobContainerUtil.Get(containerName, cancellationToken: cancellationToken).NoSync();
        Response<bool> response = await containerClient.DeleteIfExistsAsync(cancellationToken: cancellationToken).NoSync();

        if (_logger.IsEnabled(LogLevel.Debug))
            _logDeletedContainer(_logger, containerName, null);

        return response;
    }

    public async ValueTask<bool> DeleteDirectory(string containerName, string directory, CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
            _logDeletingDirectory(_logger, directory, null);

        List<BlobItem> blobs = await _blobFetchUtil.GetAllBlobItems(containerName, directory, cancellationToken).NoSync();

        var allDeleted = true;

        foreach (BlobItem? blob in blobs)
        {
            Response<bool> response = await Delete(containerName, blob.Name, cancellationToken).NoSync();

            if (!response.Value)
                allDeleted = false;
        }

        if (_logger.IsEnabled(LogLevel.Debug))
            _logDeletedDirectory(_logger, directory, null);

        return allDeleted;
    }
}
